using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace StoCash.Tests;

/// <summary>
/// The proxy and rate-limit wiring, through the real host. The test server has
/// no socket, so a startup filter plays the part of the peer: the address the
/// API would see from Caddy or from the web server.
/// </summary>
public sealed class EdgeTests(StoCashHostFactory factory) : IClassFixture<StoCashHostFactory>
{
	private const int AuthLimit = 3;

	[Fact]
	public async Task Health_answers_ok_without_credentials()
	{
		var response = await factory.CreateClient().GetAsync("/health");

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		Assert.Equal("""{"status":"ok"}""", await response.Content.ReadAsStringAsync());
	}

	[Fact]
	public async Task Sign_in_attempts_are_capped_per_caller()
	{
		var client = Host(peer: "203.0.113.9", trusted: null).CreateClient();

		var statuses = await SignInAttemptsAsync(client, AuthLimit + 1, forwardedFor: null);

		Assert.All(statuses.Take(AuthLimit), s => Assert.Equal(HttpStatusCode.Unauthorized, s));
		Assert.Equal(HttpStatusCode.TooManyRequests, statuses[^1]);
	}

	[Fact]
	public async Task A_refused_attempt_is_a_429_problem_with_the_rate_limited_code()
	{
		var client = Host(peer: "203.0.113.20", trusted: null).CreateClient();
		await SignInAttemptsAsync(client, AuthLimit, forwardedFor: null);

		var response = await client.PostAsJsonAsync(
			"/auth/sign-in",
			new { email = "nobody@example.com", password = "x" }
		);

		Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
		Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
		var body = await response.Content.ReadAsStringAsync();
		Assert.Contains("\"code\":\"rate_limited\"", body);
	}

	[Fact]
	public async Task Behind_a_trusted_proxy_each_visitor_has_their_own_bucket()
	{
		var client = Host(peer: "10.0.0.5", trusted: "10.0.0.0/8").CreateClient();

		var first = await SignInAttemptsAsync(client, AuthLimit + 1, "198.51.100.1");
		var second = await SignInAttemptsAsync(client, 1, "198.51.100.2");

		Assert.Equal(HttpStatusCode.TooManyRequests, first[^1]);
		Assert.Equal(HttpStatusCode.Unauthorized, second[0]);
	}

	[Fact]
	public async Task An_untrusted_peer_cannot_pick_a_fresh_bucket_by_claiming_an_address()
	{
		var client = Host(peer: "203.0.113.9", trusted: "10.0.0.0/8").CreateClient();

		await SignInAttemptsAsync(client, AuthLimit, "198.51.100.1");
		var spoofed = await SignInAttemptsAsync(client, 1, "198.51.100.2");

		Assert.Equal(HttpStatusCode.TooManyRequests, spoofed[0]);
	}

	private WebApplicationFactory<Program> Host(string peer, string? trusted) =>
		factory.WithWebHostBuilder(builder =>
		{
			builder.UseSetting("RateLimits:AuthPerMinute", AuthLimit.ToString());
			if (trusted is not null)
			{
				builder.UseSetting("Proxy:TrustedNetworks:0", trusted);
			}

			builder.ConfigureServices(services =>
				services.AddSingleton<IStartupFilter>(new PeerAddress(IPAddress.Parse(peer)))
			);
		});

	private static async Task<List<HttpStatusCode>> SignInAttemptsAsync(
		HttpClient client,
		int attempts,
		string? forwardedFor
	)
	{
		var statuses = new List<HttpStatusCode>();
		for (var i = 0; i < attempts; i++)
		{
			using var request = new HttpRequestMessage(HttpMethod.Post, "/auth/sign-in")
			{
				Content = JsonContent.Create(new { email = "nobody@example.com", password = "x" }),
			};
			if (forwardedFor is not null)
			{
				request.Headers.Add("X-Forwarded-For", forwardedFor);
			}

			statuses.Add((await client.SendAsync(request)).StatusCode);
		}

		return statuses;
	}

	private sealed class PeerAddress(IPAddress address) : IStartupFilter
	{
		public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
			app =>
			{
				app.Use(
					(context, nextMiddleware) =>
					{
						context.Connection.RemoteIpAddress = address;
						return nextMiddleware(context);
					}
				);
				next(app);
			};
	}
}
