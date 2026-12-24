using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// A test-mode key through the real host: it creates and reads test payments
/// only, chooses their outcome, reaches nothing else, and its payments never
/// show up where live ones do.
/// </summary>
public sealed class TestModeFlowTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	private async Task<(HttpClient Client, string Session, string TestKey)> SetUpAsync()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var issued = await SendAsync(
			client,
			HttpMethod.Post,
			"/api-keys",
			session,
			new { name = "Sandbox", test = true }
		);
		issued.EnsureSuccessStatusCode();
		var key = (await issued.Content.ReadFromJsonAsync<IssuedKeyPayload>())!;
		Assert.StartsWith("sk_test_", key.Secret, StringComparison.Ordinal);
		Assert.True(key.Key.Test);
		return (client, session, key.Secret);
	}

	private static async Task<PaymentPayload> CreatePaymentAsync(
		HttpClient client,
		string credential
	)
	{
		var created = await SendAsync(
			client,
			HttpMethod.Post,
			"/payments",
			credential,
			new { amount = 12m, currency = "EUR" }
		);
		Assert.Equal(HttpStatusCode.Created, created.StatusCode);
		return (await created.Content.ReadFromJsonAsync<PaymentPayload>())!;
	}

	[Fact]
	public async Task A_test_key_creates_test_payments_that_live_reads_never_see()
	{
		var (client, session, testKey) = await SetUpAsync();

		var test = await CreatePaymentAsync(client, testKey);
		var live = await CreatePaymentAsync(client, session);

		Assert.False(test.Livemode);
		Assert.True(live.Livemode);
		var seenLive = await SendAsync(client, HttpMethod.Get, "/payments", session);
		var seenTest = await SendAsync(client, HttpMethod.Get, "/payments", testKey);
		Assert.Equal(
			[live.Id],
			(await seenLive.Content.ReadFromJsonAsync<List<PaymentPayload>>())!.Select(p => p.Id)
		);
		Assert.Equal(
			[test.Id],
			(await seenTest.Content.ReadFromJsonAsync<List<PaymentPayload>>())!.Select(p => p.Id)
		);
		Assert.Equal(
			HttpStatusCode.NotFound,
			(await SendAsync(client, HttpMethod.Get, $"/payments/{live.Id}", testKey)).StatusCode
		);
		Assert.Equal(
			HttpStatusCode.NotFound,
			(await SendAsync(client, HttpMethod.Get, $"/payments/{test.Id}", session)).StatusCode
		);
	}

	[Fact]
	public async Task A_test_key_reaches_nothing_but_its_own_routes()
	{
		var (client, _, testKey) = await SetUpAsync();

		Assert.Equal(
			HttpStatusCode.Forbidden,
			(await SendAsync(client, HttpMethod.Get, "/payout-accounts", testKey)).StatusCode
		);
		Assert.Equal(
			HttpStatusCode.Forbidden,
			(
				await SendAsync(
					client,
					HttpMethod.Get,
					$"/payments/{Guid.NewGuid()}/activity",
					testKey
				)
			).StatusCode
		);
		Assert.Equal(
			HttpStatusCode.OK,
			(await SendAsync(client, HttpMethod.Get, "/auth/me", testKey)).StatusCode
		);
	}

	[Fact]
	public async Task Simulating_settles_a_test_payment_and_refuses_a_live_one()
	{
		var (client, session, testKey) = await SetUpAsync();
		var test = await CreatePaymentAsync(client, testKey);
		var live = await CreatePaymentAsync(client, session);

		var paid = await SendAsync(
			client,
			HttpMethod.Post,
			$"/payments/{test.Id}/simulate",
			testKey,
			new { outcome = "payment.paid" }
		);
		var again = await SendAsync(
			client,
			HttpMethod.Post,
			$"/payments/{test.Id}/simulate",
			testKey,
			new { outcome = "payment.expired" }
		);
		var onLive = await SendAsync(
			client,
			HttpMethod.Post,
			$"/payments/{live.Id}/simulate",
			session,
			new { outcome = "payment.paid" }
		);

		Assert.Equal(HttpStatusCode.OK, paid.StatusCode);
		Assert.Equal("Paid", (await paid.Content.ReadFromJsonAsync<PaymentPayload>())!.Status);
		Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
		Assert.Equal(HttpStatusCode.NotFound, onLive.StatusCode);
	}

	private sealed record KeyPayload(Guid Id, string KeyPreview, bool Test);

	private sealed record IssuedKeyPayload(KeyPayload Key, string Secret);

	private sealed record PaymentPayload(Guid Id, string Status, bool Livemode);
}
