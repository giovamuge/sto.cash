using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// Connecting Gmail directly goes through Google's consent screen: the API only
/// ever hands out Google's URL and takes Google's answer back. No route accepts
/// a password.
/// </summary>
public sealed class DirectMailboxTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	private HttpClient ConfiguredClient() =>
		factory
			.WithWebHostBuilder(builder =>
			{
				builder.UseSetting("OAuth:Google:ClientId", "test-client");
				builder.UseSetting("OAuth:Google:ClientSecret", "test-secret");
				builder.UseSetting("OAuth:RedirectBaseUrl", "https://console.test");
				builder.UseSetting("Security:EncryptionKey", Convert.ToBase64String(new byte[32]));
			})
			.CreateClient();

	/// <summary>No Google client or no key: nowhere to send the owner, nowhere safe to keep a grant.</summary>
	[Fact]
	public async Task Without_google_or_an_encryption_key_the_option_is_not_offered()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var response = await SendAsync(
			client,
			HttpMethod.Post,
			"/connected-mailboxes/gmail/authorize",
			session,
			new { }
		);

		Assert.Equal(HttpStatusCode.NotImplemented, response.StatusCode);
	}

	[Fact]
	public async Task Authorizing_hands_out_googles_consent_page_for_read_only_access()
	{
		var client = ConfiguredClient();
		var session = await SignedInSessionAsync(client, factory);

		var response = await SendAsync(
			client,
			HttpMethod.Post,
			"/connected-mailboxes/gmail/authorize",
			session,
			new { returnUrl = "/banks", loginHint = "anna@gmail.com" }
		);
		var url = (await response.Content.ReadFromJsonAsync<AuthorizePayload>())!.Url;

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		Assert.StartsWith("https://accounts.google.com/o/oauth2/v2/auth?", url);
		Assert.Contains(
			Uri.EscapeDataString("https://www.googleapis.com/auth/gmail.readonly"),
			url
		);
		Assert.Contains("access_type=offline", url);
		Assert.Contains("code_challenge=", url);
		Assert.Contains(
			Uri.EscapeDataString("https://console.test/mailboxes/google/callback"),
			url
		);
	}

	/// <summary>The callback is anonymous, so a forged one must attach nothing to anyone.</summary>
	[Fact]
	public async Task A_forged_callback_connects_nothing()
	{
		var client = ConfiguredClient();

		var response = await client.GetAsync(
			"/connected-mailboxes/gmail/callback?code=abc&state=oa_forged"
		);
		var body = (await response.Content.ReadFromJsonAsync<CallbackPayload>())!;

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
		Assert.Equal("invalid_state", body.Status);
	}

	[Fact]
	public async Task The_old_password_route_is_gone()
	{
		var client = ConfiguredClient();
		var session = await SignedInSessionAsync(client, factory);

		var response = await SendAsync(
			client,
			HttpMethod.Post,
			"/connected-mailboxes/direct",
			session,
			new { address = "anna@gmail.com", password = "abcd efgh ijkl mnop" }
		);

		Assert.True(
			response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed
		);
	}

	private sealed record AuthorizePayload(string Url);

	private sealed record CallbackPayload(string Status);
}
