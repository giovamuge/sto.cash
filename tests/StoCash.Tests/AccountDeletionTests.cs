using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// Deleting an account from inside the product, through the real host and
/// schema: everything it owns goes, every credential it held stops working,
/// and nobody else's data is touched. An API key can never do it.
/// </summary>
public sealed class AccountDeletionTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	[Fact]
	public async Task Deleting_the_account_removes_its_data_and_ends_its_session()
	{
		var client = factory.CreateClient();
		var email = UniqueEmail();
		await RegisterAsync(client, email);
		var session = await SignInAsync(client, email);
		var payment = await CreatePaymentAsync(client, session);
		await SendAsync(
			client,
			HttpMethod.Post,
			"/connected-mailboxes",
			session,
			new { address = "anna@gmail.com", provider = "Gmail" }
		);

		var response = await SendAsync(client, HttpMethod.Delete, "/auth/me", session);

		Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
		Assert.Equal(
			HttpStatusCode.Unauthorized,
			(await SendAsync(client, HttpMethod.Get, "/auth/me", session)).StatusCode
		);
		Assert.Equal(
			HttpStatusCode.NotFound,
			(await client.GetAsync($"/pay/{payment.Token}")).StatusCode
		);

		// The address is free again: deleted, not deactivated.
		await RegisterAsync(client, email);
	}

	[Fact]
	public async Task Someone_elses_data_is_untouched()
	{
		var client = factory.CreateClient();
		var anna = await SignedInSessionAsync(client, factory);
		var marco = await SignedInSessionAsync(client, factory);
		var marcos = await CreatePaymentAsync(client, marco);

		await SendAsync(client, HttpMethod.Delete, "/auth/me", anna);

		Assert.Equal(
			HttpStatusCode.OK,
			(await SendAsync(client, HttpMethod.Get, $"/payments/{marcos.Id}", marco)).StatusCode
		);
	}

	/// <summary>A key handed to a script must never be able to erase the account that issued it.</summary>
	[Fact]
	public async Task An_api_key_cannot_delete_the_account()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var created = await SendAsync(
			client,
			HttpMethod.Post,
			"/api-keys",
			session,
			new
			{
				name = "Script",
				scopes = (string[]?)null,
				expiresAt = (DateTimeOffset?)null,
			}
		);
		var key = (await created.Content.ReadFromJsonAsync<IssuedKeyPayload>())!.Secret;

		var response = await SendAsync(client, HttpMethod.Delete, "/auth/me", key);

		Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
		Assert.Equal(
			HttpStatusCode.OK,
			(await SendAsync(client, HttpMethod.Get, "/auth/me", session)).StatusCode
		);
	}

	private static async Task<PaymentPayload> CreatePaymentAsync(HttpClient client, string session)
	{
		var created = await SendAsync(
			client,
			HttpMethod.Post,
			"/payments",
			session,
			new { amount = 5m, currency = "EUR" }
		);
		return (await created.Content.ReadFromJsonAsync<PaymentPayload>())!;
	}

	private sealed record PaymentPayload(Guid Id, string Token);

	private sealed record IssuedKeyPayload(string Secret);
}
