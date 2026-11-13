using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// "I forgot my password", against the real host: a link to the account's own
/// address, a new password chosen with it, and everything the old one could
/// reach ended.
/// </summary>
public sealed class PasswordResetFlowTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	private const string NewPassword = "a brand new passphrase";

	[Fact]
	public async Task AReset_ChangesThePasswordAndEndsEverySessionAndKey()
	{
		var client = factory.CreateClient();
		var email = UniqueEmail();
		await RegisterAsync(client, email);
		var session = await SignInAsync(client, email);
		var key = await CreateApiKeyAsync(client, session);

		var token = await RequestResetAsync(client, email);
		var reset = await ResetAsync(client, token, NewPassword);

		Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
		Assert.Equal(HttpStatusCode.Unauthorized, await StatusOfMeAsync(client, session));
		Assert.Equal(HttpStatusCode.Unauthorized, await StatusOfMeAsync(client, key));
		Assert.Equal(HttpStatusCode.Unauthorized, await SignInStatusAsync(client, email, Password));
		Assert.Equal(HttpStatusCode.OK, await SignInStatusAsync(client, email, NewPassword));
	}

	[Fact]
	public async Task ALink_WorksOnce()
	{
		var client = factory.CreateClient();
		var email = UniqueEmail();
		await RegisterAsync(client, email);
		var token = await RequestResetAsync(client, email);
		await ResetAsync(client, token, NewPassword);

		var replay = await ResetAsync(client, token, "yet another passphrase");

		Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);
		Assert.Equal(HttpStatusCode.OK, await SignInStatusAsync(client, email, NewPassword));
	}

	[Fact]
	public async Task AskingAgain_RetiresTheEarlierLink()
	{
		var client = factory.CreateClient();
		var email = UniqueEmail();
		await RegisterAsync(client, email);
		var first = await RequestResetAsync(client, email);
		await RequestResetAsync(client, email);

		var stale = await ResetAsync(client, first, NewPassword);

		Assert.Equal(HttpStatusCode.BadRequest, stale.StatusCode);
	}

	/// <summary>A short password is refused without spending the link.</summary>
	[Fact]
	public async Task AWeakPassword_LeavesTheLinkUsable()
	{
		var client = factory.CreateClient();
		var email = UniqueEmail();
		await RegisterAsync(client, email);
		var token = await RequestResetAsync(client, email);

		var weak = await ResetAsync(client, token, "short");
		var retry = await ResetAsync(client, token, NewPassword);

		Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
		Assert.Equal(HttpStatusCode.NoContent, retry.StatusCode);
	}

	/// <summary>The answer never says whether the address has an account.</summary>
	[Fact]
	public async Task AnUnknownAddress_IsAcceptedAndMailsNothing()
	{
		var client = factory.CreateClient();
		var email = UniqueEmail();

		var response = await client.PostAsJsonAsync("/auth/forgot-password", new { email });

		Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
		Assert.DoesNotContain(factory.Emails.SentMessages, message => message.To == email);
	}

	/// <summary>A verification token is not a reset token, whatever table it sits in.</summary>
	[Fact]
	public async Task AVerificationToken_ResetsNothing()
	{
		var client = factory.CreateClient();
		var email = UniqueEmail();
		await RegisterAsync(client, email);

		var response = await ResetAsync(
			client,
			ExtractVerificationToken(factory, email),
			NewPassword
		);

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
		Assert.Equal(HttpStatusCode.OK, await SignInStatusAsync(client, email, Password));
	}

	private async Task<string> RequestResetAsync(HttpClient client, string email)
	{
		var response = await client.PostAsJsonAsync("/auth/forgot-password", new { email });
		Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

		var sent = factory.Emails.SentMessages.Last(message => message.To == email);
		Assert.Contains("/reset-password?token=pr_", sent.Body, StringComparison.Ordinal);
		return ExtractVerificationToken(factory, email);
	}

	private static Task<HttpResponseMessage> ResetAsync(
		HttpClient client,
		string token,
		string password
	) => client.PostAsJsonAsync("/auth/reset-password", new { token, password });

	private static async Task<HttpStatusCode> StatusOfMeAsync(
		HttpClient client,
		string credential
	) => (await SendAsync(client, HttpMethod.Get, "/auth/me", credential)).StatusCode;

	private static async Task<HttpStatusCode> SignInStatusAsync(
		HttpClient client,
		string email,
		string password
	) => (await client.PostAsJsonAsync("/auth/sign-in", new { email, password })).StatusCode;

	private static async Task<string> CreateApiKeyAsync(HttpClient client, string session)
	{
		var response = await SendAsync(
			client,
			HttpMethod.Post,
			"/api-keys",
			session,
			new { name = "integration" }
		);
		response.EnsureSuccessStatusCode();
		return (await response.Content.ReadFromJsonAsync<ApiKeyPayload>())!.Secret;
	}

	private sealed record ApiKeyPayload(string Secret);
}
