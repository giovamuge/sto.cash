using System.Net;

namespace StoCash.Identity.Tests;

/// <summary>
/// How GitHub's two responses become one identity. The verified flag is the
/// part with consequences: it is what decides whether the resulting identity
/// may claim an existing StoCash account, so reporting an unverified address
/// as verified would be an account-takeover bug.
/// </summary>
public class GitHubIdentityTests
{
	private const string TokenEndpoint = "https://github.com/login/oauth/access_token";
	private const string UserEndpoint = "https://api.github.com/user";
	private const string EmailsEndpoint = "https://api.github.com/user/emails";

	private const string UserBody = """{"id":42,"login":"anna","name":"Anna Doe","email":null}""";

	private static async Task<ExternalIdentity?> ExchangeAsync(string emailsBody)
	{
		var handler = new StubHttpMessageHandler(
			new Dictionary<string, (HttpStatusCode, string)>
			{
				[TokenEndpoint] = (HttpStatusCode.OK, """{"access_token":"gho_test"}"""),
				[UserEndpoint] = (HttpStatusCode.OK, UserBody),
				[EmailsEndpoint] = (HttpStatusCode.OK, emailsBody),
			}
		);

		var provider = new GitHubAuthProvider(
			new HttpClient(handler),
			Microsoft.Extensions.Options.Options.Create(
				new OAuthOptions
				{
					GitHub = new OAuthProviderCredentials
					{
						ClientId = "id",
						ClientSecret = "secret",
					},
				}
			)
		);

		return await provider.ExchangeCodeAsync("code", "verifier", "https://sto.cash/cb");
	}

	[Fact]
	public async Task Prefers_the_primary_verified_address()
	{
		var identity = await ExchangeAsync(
			"""
			[{"email":"old@example.com","primary":false,"verified":true},
			 {"email":"anna@example.com","primary":true,"verified":true}]
			"""
		);

		Assert.NotNull(identity);
		Assert.Equal("anna@example.com", identity.Value.Email);
		Assert.True(identity.Value.EmailVerified);
		Assert.Equal("42", identity.Value.Subject);
		Assert.Equal("Anna Doe", identity.Value.DisplayName);
	}

	[Fact]
	public async Task Falls_back_to_any_verified_address_when_the_primary_is_not()
	{
		var identity = await ExchangeAsync(
			"""
			[{"email":"unconfirmed@example.com","primary":true,"verified":false},
			 {"email":"anna@example.com","primary":false,"verified":true}]
			"""
		);

		Assert.NotNull(identity);
		Assert.Equal("anna@example.com", identity.Value.Email);
		Assert.True(identity.Value.EmailVerified);
	}

	/// <summary>
	/// With nothing verified, the address still comes through — a new account
	/// can be opened with it — but it must be flagged unverified so it can
	/// never claim an account that already exists.
	/// </summary>
	[Fact]
	public async Task Reports_an_unverified_address_as_unverified()
	{
		var identity = await ExchangeAsync(
			"""[{"email":"anna@example.com","primary":true,"verified":false}]"""
		);

		Assert.NotNull(identity);
		Assert.False(identity.Value.EmailVerified);
	}

	/// <summary>
	/// GitHub reports a null address on /user whenever the account keeps it
	/// private, which is why /user/emails is always consulted.
	/// </summary>
	[Fact]
	public async Task Finds_an_address_even_when_the_profile_hides_it()
	{
		var identity = await ExchangeAsync(
			"""[{"email":"anna@example.com","primary":true,"verified":true}]"""
		);

		Assert.NotNull(identity);
		Assert.Equal("anna@example.com", identity.Value.Email);
	}

	[Fact]
	public async Task Gives_up_when_there_is_no_address_at_all()
	{
		Assert.Null(await ExchangeAsync("[]"));
	}

	[Fact]
	public async Task Gives_up_when_the_token_exchange_fails()
	{
		var handler = new StubHttpMessageHandler(
			new Dictionary<string, (HttpStatusCode, string)>
			{
				[TokenEndpoint] = (
					HttpStatusCode.BadRequest,
					"""{"error":"bad_verification_code"}"""
				),
			}
		);

		var provider = new GitHubAuthProvider(
			new HttpClient(handler),
			Microsoft.Extensions.Options.Options.Create(new OAuthOptions())
		);

		Assert.Null(await provider.ExchangeCodeAsync("code", "verifier", "https://sto.cash/cb"));
	}
}
