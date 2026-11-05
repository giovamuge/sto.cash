using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// The payer's view: the only route reachable without an account, so the only
/// one where what is *not* returned matters as much as what is.
/// </summary>
public sealed class PublicPaymentTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	private async Task<PaymentPayload> CreateAsync(HttpClient client)
	{
		var session = await SignedInSessionAsync(client, factory);
		var response = await SendAsync(
			client,
			HttpMethod.Post,
			"/payments",
			session,
			new
			{
				amount = 42.50m,
				currency = "EUR",
				expectedPayerIban = "IT60X0542811101000000123456",
				callbackUrl = "https://example.com/paid?token={token}",
			}
		);
		response.EnsureSuccessStatusCode();

		return (await response.Content.ReadFromJsonAsync<PaymentPayload>())!;
	}

	[Fact]
	public async Task Anyone_holding_the_token_can_see_what_is_owed()
	{
		var client = factory.CreateClient();
		var payment = await CreateAsync(client);

		// No Authorization header at all: this is the payer, not the owner.
		var response = await client.GetAsync($"/pay/{payment.Token}");

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);

		var view = await response.Content.ReadFromJsonAsync<PublicPayload>();
		Assert.Equal(payment.Token, view!.Token);
		Assert.Equal(42.50m, view.Amount);
		Assert.Equal("EUR", view.Currency);
		Assert.Equal("Pending", view.Status);
	}

	/// <summary>
	/// The owner's fields must not travel to whoever holds a token. This is
	/// the assertion that would catch a future field being added to the
	/// payment and leaking through by default.
	/// </summary>
	[Fact]
	public async Task The_public_view_carries_none_of_the_owners_fields()
	{
		var client = factory.CreateClient();
		var payment = await CreateAsync(client);

		var body = await client.GetStringAsync($"/pay/{payment.Token}");

		Assert.DoesNotContain("IT60X054", body, StringComparison.Ordinal);
		Assert.DoesNotContain("callback", body, StringComparison.OrdinalIgnoreCase);
		Assert.DoesNotContain("ownerUserId", body, StringComparison.OrdinalIgnoreCase);
		Assert.DoesNotContain("expectedPayerIban", body, StringComparison.OrdinalIgnoreCase);
	}

	/// <summary>
	/// Tokens are shown as PAY-X7K29Q4M and retyped by hand, so the dashed
	/// form has to resolve to the same payment.
	/// </summary>
	[Fact]
	public async Task The_dashed_display_form_resolves_to_the_same_payment()
	{
		var client = factory.CreateClient();
		var payment = await CreateAsync(client);
		var dashed = $"{payment.Token[..3]}-{payment.Token[3..]}";

		var response = await client.GetAsync($"/pay/{dashed}");

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		var view = await response.Content.ReadFromJsonAsync<PublicPayload>();
		Assert.Equal(payment.Token, view!.Token);
	}

	[Fact]
	public async Task An_unknown_token_is_not_found()
	{
		var client = factory.CreateClient();

		var response = await client.GetAsync("/pay/PAY00000000");

		Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
	}

	private sealed record PaymentPayload(Guid Id, string Token);

	private sealed record PublicPayload(
		string Token,
		decimal Amount,
		string Currency,
		string Status
	);
}
