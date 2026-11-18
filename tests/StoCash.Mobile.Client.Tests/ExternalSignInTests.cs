using System.Buffers.Text;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace StoCash.Mobile.Client.Tests;

/// <summary>
/// Signing in through a provider from the phone: which buttons to show, where
/// the sheet opens, and collecting the session with the app's verifier.
///
/// Fixtures are made per run or are plainly fake: the verifier and challenge
/// are generated as the app generates them, and every token reads as a test
/// value, so nothing here looks like — or could be mistaken for — a working
/// credential, and a secret scanner has nothing to flag. Each test also pins
/// what must not happen: no session riding on an anonymous call, the verifier
/// never leaving the app before the exchange, a provider name unable to
/// change where the sheet opens.
/// </summary>
public class ExternalSignInTests
{
	/// <summary>A session the device already holds, which none of these calls may carry.</summary>
	private const string HeldSession = "st_TESTONLYHELDSESSIONXXXXXX";

	private const string IssuedSession = "st_TESTONLYISSUEDSESSIONXXX";

	private const string HandoffCode = "ah_TESTONLYHANDOFFCODEXXXXX";

	[Fact]
	public async Task The_offered_providers_are_read_without_the_held_session()
	{
		var handler = new StubHttp(HttpStatusCode.OK, """["google","apple"]""");

		var providers = await StubHttp.Client(handler, HeldSession).ListAuthProvidersAsync();

		Assert.Equal(["google", "apple"], providers);
		Assert.Equal("/auth/providers", handler.LastRequest!.RequestUri!.AbsolutePath);
		Assert.Null(handler.LastRequest.Headers.Authorization);
	}

	[Fact]
	public void The_sheet_opens_on_the_apis_start_route_with_the_challenge_and_never_the_verifier()
	{
		var (verifier, challenge) = NewPkcePair();

		var url = StubHttp
			.Client(new StubHttp(HttpStatusCode.OK))
			.ExternalSignInStartUrl("apple", challenge);

		Assert.Equal("api.example", url.Host);
		Assert.Equal("/auth/apple/start", url.AbsolutePath);
		Assert.Equal($"?appChallenge={challenge}", url.Query);
		Assert.DoesNotContain(verifier, url.ToString(), StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("../admin")]
	[InlineData("apple/start?appChallenge=attacker#")]
	[InlineData("https://evil.example/")]
	public void A_provider_name_cannot_move_the_sheet_off_the_start_route(string provider)
	{
		var (_, challenge) = NewPkcePair();

		var url = StubHttp
			.Client(new StubHttp(HttpStatusCode.OK))
			.ExternalSignInStartUrl(provider, challenge);

		Assert.Equal("api.example", url.Host);
		Assert.Equal(3, url.Segments.Length - 1);
		Assert.Equal("/auth/", string.Concat(url.Segments[..2]));
		Assert.Equal("start", url.Segments[^1]);
		Assert.Equal($"?appChallenge={challenge}", url.Query);
	}

	[Fact]
	public async Task The_code_and_verifier_are_traded_for_a_session_without_the_held_one()
	{
		var (verifier, _) = NewPkcePair();
		var handler = new StubHttp(
			HttpStatusCode.OK,
			$$$"""{"token":"{{{IssuedSession}}}","user":{"id":"00000000-0000-0000-0000-000000000001","email":"test@example.invalid","displayName":null,"emailVerified":true,"canSignInWithPassword":false,"defaultCallbackUrl":null}}"""
		);

		var result = await StubHttp
			.Client(handler, HeldSession)
			.ExchangeAppSignInAsync(HandoffCode, verifier);

		Assert.Equal(IssuedSession, result.Token);
		Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
		Assert.Equal("/auth/app/exchange", handler.LastRequest.RequestUri!.AbsolutePath);
		Assert.Empty(handler.LastRequest.RequestUri.Query);
		Assert.Null(handler.LastRequest.Headers.Authorization);
		Assert.Equal(
			$$"""{"code":"{{HandoffCode}}","verifier":"{{verifier}}"}""",
			handler.LastBody
		);
	}

	[Fact]
	public async Task A_refused_exchange_is_an_error_not_a_session()
	{
		var (verifier, _) = NewPkcePair();
		var handler = new StubHttp(
			HttpStatusCode.BadRequest,
			"""{"code":"invalid_handoff","detail":"The sign-in could not be collected."}"""
		);

		await Assert.ThrowsAsync<ApiException>(() =>
			StubHttp.Client(handler).ExchangeAppSignInAsync(HandoffCode, verifier)
		);
	}

	/// <summary>A fresh verifier and its S256 challenge, made the way the app makes them.</summary>
	private static (string Verifier, string Challenge) NewPkcePair()
	{
		var verifier = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
		var challenge = Base64Url.EncodeToString(
			SHA256.HashData(Encoding.ASCII.GetBytes(verifier))
		);
		return (verifier, challenge);
	}
}
