using System.Net;

namespace StoCash.Mobile.Client.Tests;

/// <summary>
/// The sign-in path, which is what the button on the first screen runs.
///
/// The response bodies here are copied from what StoCash.Api actually returns,
/// so a change to the API's casing or to its enum handling fails here rather
/// than on a phone.
/// </summary>
public class SignInTests
{
	private const string Body = """
		{
		  "token": "st_PZWQT6CTH5GAV34K6RQ5RK65ZB",
		  "user": {
		    "id": "09ec07bc-0575-4e84-b0bd-f2a29e12ca09",
		    "email": "demo@sto.cash",
		    "displayName": "Demo",
		    "emailVerified": false,
		    "canSignInWithPassword": true,
		    "defaultCallbackUrl": null
		  }
		}
		""";

	[Fact]
	public async Task SignIn_ReadsTheTokenAndTheUser()
	{
		var handler = new StubHttp(HttpStatusCode.OK, Body);

		var result = await StubHttp.Client(handler).SignInAsync("demo@sto.cash", "demo12345678");

		Assert.Equal("st_PZWQT6CTH5GAV34K6RQ5RK65ZB", result.Token);
		Assert.Equal("demo@sto.cash", result.User.Email);
		Assert.False(result.User.EmailVerified);
	}

	/// <summary>
	/// The request has to be camelCase too. Source-generated serialisation gets
	/// this from one attribute, and one attribute is one thing to get wrong.
	/// </summary>
	[Fact]
	public async Task SignIn_SendsTheCredentialsTheApiExpects()
	{
		var handler = new StubHttp(HttpStatusCode.OK, Body);

		await StubHttp.Client(handler).SignInAsync("demo@sto.cash", "demo12345678");

		Assert.Contains("\"email\":\"demo@sto.cash\"", handler.LastBody);
		Assert.Contains("\"password\":\"demo12345678\"", handler.LastBody);
	}

	/// <summary>Sign-in is the one call that must not carry a stale bearer token.</summary>
	[Fact]
	public async Task SignIn_DoesNotSendAnExistingSession()
	{
		var handler = new StubHttp(HttpStatusCode.OK, Body);

		await StubHttp.Client(handler, token: "st_old").SignInAsync("demo@sto.cash", "pw");

		Assert.Null(handler.LastRequest!.Headers.Authorization);
	}

	[Fact]
	public async Task SignIn_WithWrongPassword_ReportsUnauthorized()
	{
		var handler = new StubHttp(HttpStatusCode.Unauthorized, "{}");

		var failure = await Assert.ThrowsAsync<ApiException>(() =>
			StubHttp.Client(handler).SignInAsync("demo@sto.cash", "wrong")
		);

		Assert.True(failure.IsUnauthorized);
	}

	/// <summary>
	/// A dead network is not a rejected credential. The screen offers to retry
	/// for one and to correct the password for the other, so the client has to
	/// keep them apart.
	/// </summary>
	[Fact]
	public async Task SignIn_WithNoNetwork_ReportsUnavailableRatherThanRejected()
	{
		var handler = new StubHttp(new HttpRequestException("connection refused"));

		await Assert.ThrowsAsync<ApiUnavailableException>(() =>
			StubHttp.Client(handler).SignInAsync("demo@sto.cash", "demo12345678")
		);
	}

	/// <summary>
	/// Asking for a reset link: the address as the API reads it, and — like
	/// sign-in — never a session the phone may still be holding.
	/// </summary>
	[Fact]
	public async Task ForgotPassword_SendsTheAddressWithoutASession()
	{
		var handler = new StubHttp(HttpStatusCode.Accepted);

		await StubHttp.Client(handler, token: "st_old").ForgotPasswordAsync("demo@sto.cash");

		Assert.Equal("/auth/forgot-password", handler.LastRequest!.RequestUri!.AbsolutePath);
		Assert.Equal("{\"email\":\"demo@sto.cash\"}", handler.LastBody);
		Assert.Null(handler.LastRequest.Headers.Authorization);
	}
}
