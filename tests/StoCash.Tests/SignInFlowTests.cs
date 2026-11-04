using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>Exchanging credentials for a session, and ending it again.</summary>
public sealed class SignInFlowTests(StoCashHostFactory factory) : IClassFixture<StoCashHostFactory>
{
	[Fact]
	public async Task SignIn_ReturnsASessionThatReachesAProtectedEndpoint()
	{
		var client = factory.CreateClient();
		var email = UniqueEmail();
		await RegisterAsync(client, email);

		var token = await SignInAsync(client, email);
		var me = await SendAsync(client, HttpMethod.Get, "/auth/me", token);

		Assert.Equal(HttpStatusCode.OK, me.StatusCode);
		var user = await me.Content.ReadFromJsonAsync<UserPayload>();
		Assert.Equal(email, user!.Email);
	}

	[Fact]
	public async Task SignIn_RefusesAWrongPassword()
	{
		var client = factory.CreateClient();
		var email = UniqueEmail();
		await RegisterAsync(client, email);

		var response = await client.PostAsJsonAsync(
			"/auth/sign-in",
			new { email, password = "not the password" }
		);

		Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
	}

	/// <summary>An unknown address must fail exactly like a wrong password.</summary>
	[Fact]
	public async Task SignIn_RefusesAnUnknownAddressTheSameWay()
	{
		var client = factory.CreateClient();

		var response = await client.PostAsJsonAsync(
			"/auth/sign-in",
			new { email = UniqueEmail(), password = Password }
		);

		Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
	}

	[Fact]
	public async Task ProtectedEndpoints_RejectAMissingCredential()
	{
		var client = factory.CreateClient();

		var response = await client.GetAsync("/auth/me");

		Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
	}

	[Theory]
	[InlineData("st_NOTAREALTOKENAAAAAAAAAAAAAAA")]
	[InlineData("sk_NOTAREALKEYAAAAAAAAAAAAAAAAA")]
	[InlineData("no-recognizable-prefix")]
	public async Task ProtectedEndpoints_RejectABogusCredential(string credential)
	{
		var client = factory.CreateClient();

		var response = await SendAsync(client, HttpMethod.Get, "/auth/me", credential);

		Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
	}

	[Fact]
	public async Task SignOut_EndsTheSessionImmediately()
	{
		var client = factory.CreateClient();
		var token = await SignedInSessionAsync(client, factory);

		await SendAsync(client, HttpMethod.Post, "/auth/sign-out", token);

		var after = await SendAsync(client, HttpMethod.Get, "/auth/me", token);
		Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
	}

	/// <summary>
	/// Signing in twice gives two independent sessions; ending one must not
	/// end the other.
	/// </summary>
	[Fact]
	public async Task SignOut_LeavesOtherSessionsAlone()
	{
		var client = factory.CreateClient();
		var email = UniqueEmail();
		await RegisterAsync(client, email);

		var laptop = await SignInAsync(client, email);
		var phone = await SignInAsync(client, email);

		await SendAsync(client, HttpMethod.Post, "/auth/sign-out", laptop);

		var stillIn = await SendAsync(client, HttpMethod.Get, "/auth/me", phone);
		Assert.Equal(HttpStatusCode.OK, stillIn.StatusCode);
	}

	[Fact]
	public async Task SignOutEverywhere_EndsEverySessionAtOnce()
	{
		var client = factory.CreateClient();
		var email = UniqueEmail();
		await RegisterAsync(client, email);

		var laptop = await SignInAsync(client, email);
		var phone = await SignInAsync(client, email);

		await SendAsync(client, HttpMethod.Post, "/auth/sign-out-everywhere", laptop);

		Assert.Equal(
			HttpStatusCode.Unauthorized,
			(await SendAsync(client, HttpMethod.Get, "/auth/me", phone)).StatusCode
		);
	}
}
