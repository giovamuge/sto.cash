using System.Net;

namespace StoCash.Mobile.Client.Tests;

/// <summary>
/// Signing in through a provider from the phone: which buttons to show, where
/// the sheet opens, and collecting the session with the app's verifier.
/// </summary>
public class ExternalSignInTests
{
	[Fact]
	public async Task The_offered_providers_are_read_without_a_session()
	{
		var handler = new StubHttp(HttpStatusCode.OK, """["google","apple"]""");

		var providers = await StubHttp.Client(handler).ListAuthProvidersAsync();

		Assert.Equal(["google", "apple"], providers);
		Assert.Equal("/auth/providers", handler.LastRequest!.RequestUri!.AbsolutePath);
		Assert.Null(handler.LastRequest.Headers.Authorization);
	}

	[Fact]
	public void The_sheet_opens_on_the_apis_start_route_with_the_challenge()
	{
		var url = StubHttp
			.Client(new StubHttp(HttpStatusCode.OK))
			.ExternalSignInStartUrl("apple", "E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM");

		Assert.Equal("/auth/apple/start", url.AbsolutePath);
		Assert.Equal("?appChallenge=E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM", url.Query);
	}

	[Fact]
	public async Task The_code_and_verifier_are_traded_for_the_session()
	{
		var handler = new StubHttp(
			HttpStatusCode.OK,
			"""{"token":"st_PZWQT6CTH5GAV34K6RQ5RK65ZB","user":{"id":"09ec07bc-0575-4e84-b0bd-f2a29e12ca09","email":"anna@example.com","displayName":null,"emailVerified":true,"canSignInWithPassword":false,"defaultCallbackUrl":null}}"""
		);

		var result = await StubHttp.Client(handler).ExchangeAppSignInAsync("ah_CODE", "verifier");

		Assert.Equal("st_PZWQT6CTH5GAV34K6RQ5RK65ZB", result.Token);
		Assert.Equal("/auth/app/exchange", handler.LastRequest!.RequestUri!.AbsolutePath);
		Assert.Equal("""{"code":"ah_CODE","verifier":"verifier"}""", handler.LastBody);
	}
}
