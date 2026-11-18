using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>Signing up and proving the address, against the real host.</summary>
public sealed class RegistrationFlowTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	[Fact]
	public async Task Register_CreatesAnUnverifiedAccountAndEmailsALink()
	{
		var client = factory.CreateClient();
		var email = UniqueEmail();

		var response = await client.PostAsJsonAsync(
			"/auth/register",
			new
			{
				email,
				password = Password,
				displayName = "Anna",
			}
		);

		Assert.Equal(HttpStatusCode.Created, response.StatusCode);
		var user = await response.Content.ReadFromJsonAsync<UserPayload>();
		Assert.NotNull(user);
		Assert.False(user.EmailVerified);

		var sent = factory.Emails.SentMessages.Last(message => message.To == email);
		// The web page, not the API route behind it: the link opens in a browser.
		Assert.Contains("sto.cash/verify-email?token=ev_", sent.Body, StringComparison.Ordinal);
	}

	[Fact]
	public async Task Register_RejectsAShortPassword()
	{
		var client = factory.CreateClient();

		var response = await client.PostAsJsonAsync(
			"/auth/register",
			new
			{
				email = UniqueEmail(),
				password = "short",
				displayName = (string?)null,
			}
		);

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
	}

	[Fact]
	public async Task Register_RefusesAnAddressThatAlreadySignedUp()
	{
		var client = factory.CreateClient();
		var email = UniqueEmail();
		await RegisterAsync(client, email);

		var again = await client.PostAsJsonAsync(
			"/auth/register",
			new
			{
				email,
				password = Password,
				displayName = "Impostor",
			}
		);

		Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
	}

	[Fact]
	public async Task VerifyEmail_RedeemsTheEmailedLinkExactlyOnce()
	{
		var client = factory.CreateClient();
		var email = UniqueEmail();
		await RegisterAsync(client, email);
		var token = ExtractVerificationToken(factory, email);

		var first = await client.GetAsync($"/auth/verify-email?token={token}");
		var second = await client.GetAsync($"/auth/verify-email?token={token}");

		Assert.Equal(HttpStatusCode.OK, first.StatusCode);
		Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
	}

	[Fact]
	public async Task VerifyEmail_MarksTheAccountVerified()
	{
		var client = factory.CreateClient();
		var email = UniqueEmail();
		await RegisterAsync(client, email);

		await client.GetAsync(
			$"/auth/verify-email?token={ExtractVerificationToken(factory, email)}"
		);

		var session = await SignInAsync(client, email);
		var me = await SendAsync(client, HttpMethod.Get, "/auth/me", session);
		var user = await me.Content.ReadFromJsonAsync<UserPayload>();

		Assert.True(user!.EmailVerified);
	}

	[Fact]
	public async Task VerifyEmail_RejectsAnUnknownToken()
	{
		var client = factory.CreateClient();

		var response = await client.GetAsync(
			"/auth/verify-email?token=ev_NOTAREALTOKENAAAAAAAAAAA"
		);

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
	}

	/// <summary>
	/// Always accepted, whether or not the address exists: answering
	/// differently would make this an account-enumeration endpoint.
	/// </summary>
	[Fact]
	public async Task ResendVerification_RevealsNothingAboutTheAddress()
	{
		var client = factory.CreateClient();

		var unknown = await client.PostAsJsonAsync(
			"/auth/resend-verification",
			new { email = UniqueEmail() }
		);

		Assert.Equal(HttpStatusCode.Accepted, unknown.StatusCode);
	}
}
