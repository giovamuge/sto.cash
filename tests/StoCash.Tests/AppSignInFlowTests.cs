using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using StoCash.Application.Abstractions;
using StoCash.Domain.Identity;

namespace StoCash.Tests;

/// <summary>
/// The phone app signing in through a provider, through the real host: the
/// callback answers with a handoff code instead of a session, and only the
/// verifier behind the app's challenge turns that code into one.
/// </summary>
public sealed class AppSignInFlowTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	private const string Verifier = "dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk";

	[Fact]
	public async Task The_app_collects_its_session_with_the_verifier()
	{
		var client = Host()
			.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

		var state = await StartAsync(client, Pkce.Challenge(Verifier));
		var callback = await client.GetFromJsonAsync<HandoffPayload>(
			$"/auth/google/callback?code=subject-{Guid.NewGuid():N}&state={state}"
		);
		Assert.StartsWith(CredentialToken.AppHandoffPrefix, callback!.Handoff);

		var stolen = await client.PostAsJsonAsync(
			"/auth/app/exchange",
			new { code = callback.Handoff, verifier = new string('A', 43) }
		);
		Assert.Equal(HttpStatusCode.BadRequest, stolen.StatusCode);

		var exchanged = await client.PostAsJsonAsync(
			"/auth/app/exchange",
			new { code = callback.Handoff, verifier = Verifier }
		);
		exchanged.EnsureSuccessStatusCode();
		var session = (await exchanged.Content.ReadFromJsonAsync<SessionPayload>())!;

		using var me = new HttpRequestMessage(HttpMethod.Get, "/auth/me");
		me.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
		Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(me)).StatusCode);
	}

	[Fact]
	public async Task A_browser_sign_in_still_gets_its_session_directly()
	{
		var client = Host()
			.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

		var state = await StartAsync(
			client,
			challenge: null,
			returnUrl: "/auth/app/" + Pkce.Challenge(Verifier)
		);
		var callback = await client.GetFromJsonAsync<SessionPayload>(
			$"/auth/google/callback?code=subject-{Guid.NewGuid():N}&state={state}"
		);

		// The app's return path cannot be asked for by a browser: it is dropped.
		Assert.StartsWith(CredentialToken.SessionPrefix, callback!.Token);
	}

	[Fact]
	public async Task A_malformed_challenge_is_refused_at_the_start()
	{
		var client = Host()
			.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

		var response = await client.GetAsync("/auth/google/start?appChallenge=too-short");

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
	}

	private static async Task<string> StartAsync(
		HttpClient client,
		string? challenge,
		string? returnUrl = null
	)
	{
		var query = challenge is null
			? $"?returnUrl={Uri.EscapeDataString(returnUrl!)}"
			: $"?appChallenge={challenge}";
		var start = await client.GetAsync($"/auth/google/start{query}");
		Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);

		return start.Headers.Location!.Query.Split("state=")[1];
	}

	private WebApplicationFactory<Program> Host() =>
		factory.WithWebHostBuilder(builder =>
			builder.ConfigureTestServices(services =>
				services.AddSingleton<IExternalAuthProvider, FakeProvider>()
			)
		);

	/// <summary>Google, as far as the flow can tell: the code names the subject.</summary>
	private sealed class FakeProvider : IExternalAuthProvider
	{
		public AuthProvider Provider => AuthProvider.Google;

		public string BuildAuthorizationUrl(
			string state,
			string codeChallenge,
			string redirectUri
		) => $"https://provider.test/authorize?state={state}";

		public Task<ExternalIdentity?> ExchangeCodeAsync(
			string code,
			string codeVerifier,
			string redirectUri,
			CancellationToken cancellationToken = default
		) =>
			Task.FromResult<ExternalIdentity?>(
				new ExternalIdentity(AuthProvider.Google, code, $"{code}@example.com", true, "Anna")
			);
	}

	private sealed record HandoffPayload(string Handoff);

	private sealed record SessionPayload(string Token);
}
