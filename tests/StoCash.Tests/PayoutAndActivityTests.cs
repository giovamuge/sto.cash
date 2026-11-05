using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// Payout accounts, the payee block a payer is shown, and the activity the
/// owner reads back — end to end against the real host.
/// </summary>
public sealed class PayoutAndActivityTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	private const string Iban = "IT60X0542811101000000123456";

	private static Task<HttpResponseMessage> CreateAccountAsync(
		HttpClient client,
		string session,
		object body
	) => SendAsync(client, HttpMethod.Post, "/payout-accounts", session, body);

	private static async Task<PaymentPayload> CreatePaymentAsync(HttpClient client, string session)
	{
		var response = await SendAsync(
			client,
			HttpMethod.Post,
			"/payments",
			session,
			new { amount = 42.50m, currency = "EUR" }
		);
		response.EnsureSuccessStatusCode();

		return (await response.Content.ReadFromJsonAsync<PaymentPayload>())!;
	}

	[Fact]
	public async Task The_first_payout_account_becomes_the_default()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var created = await CreateAccountAsync(
			client,
			session,
			new
			{
				displayName = "Main",
				iban = Iban,
				holderName = "Anna Rossi",
			}
		);

		Assert.Equal(HttpStatusCode.Created, created.StatusCode);
		var account = await created.Content.ReadFromJsonAsync<AccountPayload>();

		Assert.True(account!.IsDefault);
		Assert.True(account.SupportsSepaQr);
	}

	[Fact]
	public async Task An_account_with_no_way_to_be_paid_is_refused()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var response = await CreateAccountAsync(client, session, new { displayName = "Empty" });

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
	}

	/// <summary>
	/// The payer needs the IBAN and holder name to pay at all — that is the
	/// one part of the owner's data which is meant to travel.
	/// </summary>
	[Fact]
	public async Task The_payer_sees_the_payee_details_they_need()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		await CreateAccountAsync(
			client,
			session,
			new
			{
				displayName = "Main",
				iban = Iban,
				holderName = "Anna Rossi",
				payPalHandle = "https://paypal.me/annarossi",
			}
		);

		var payment = await CreatePaymentAsync(client, session);

		// No credential at all: this is the payer.
		var view = await client.GetFromJsonAsync<PublicPayload>($"/pay/{payment.Token}");

		Assert.Equal(Iban, view!.Payee!.Iban);
		Assert.Equal("Anna Rossi", view.Payee.HolderName);
		Assert.Equal("annarossi", view.Payee.PayPalHandle);
	}

	/// <summary>
	/// The payee block carries what is needed to pay and nothing that is the
	/// owner's own bookkeeping.
	/// </summary>
	[Fact]
	public async Task The_payee_block_leaks_no_owner_bookkeeping()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		await CreateAccountAsync(
			client,
			session,
			new
			{
				displayName = "A name only the owner should see",
				iban = Iban,
				holderName = "Anna Rossi",
			}
		);
		var payment = await CreatePaymentAsync(client, session);

		var body = await client.GetStringAsync($"/pay/{payment.Token}");

		Assert.DoesNotContain("only the owner should see", body, StringComparison.Ordinal);
		Assert.DoesNotContain("isDefault", body, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public async Task A_payment_with_no_configured_account_still_shows_the_amount()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var payment = await CreatePaymentAsync(client, session);

		var view = await client.GetFromJsonAsync<PublicPayload>($"/pay/{payment.Token}");

		Assert.Null(view!.Payee);
		Assert.Equal(42.50m, view.Amount);
	}

	[Fact]
	public async Task Activity_recorded_by_the_payer_is_read_back_by_the_owner()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var payment = await CreatePaymentAsync(client, session);

		// Anonymous writes, exactly as the payer's browser would.
		await client.PostAsJsonAsync($"/pay/{payment.Token}/events", new { kind = "Opened" });
		await client.PostAsJsonAsync(
			$"/pay/{payment.Token}/events",
			new { kind = "MethodSelected", method = "SepaTransfer" }
		);

		var response = await SendAsync(
			client,
			HttpMethod.Get,
			$"/payments/{payment.Id}/activity",
			session
		);
		var events = await response.Content.ReadFromJsonAsync<List<ActivityPayload>>();

		Assert.Equal(2, events!.Count);
		// Newest first.
		Assert.Equal("MethodSelected", events[0].Kind);
		Assert.Equal("SepaTransfer", events[0].Method);
		Assert.Equal("Opened", events[1].Kind);
	}

	/// <summary>
	/// The write must be incapable of touching payment state: an "opened"
	/// event must never be able to look like a reconciliation.
	/// </summary>
	[Fact]
	public async Task Recording_activity_never_changes_the_payment()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var payment = await CreatePaymentAsync(client, session);

		await client.PostAsJsonAsync($"/pay/{payment.Token}/events", new { kind = "Opened" });

		var view = await client.GetFromJsonAsync<PublicPayload>($"/pay/{payment.Token}");

		Assert.Equal("Pending", view!.Status);
	}

	[Fact]
	public async Task Activity_for_someone_elses_payment_is_not_found()
	{
		var client = factory.CreateClient();
		var owner = await SignedInSessionAsync(client, factory);
		var payment = await CreatePaymentAsync(client, owner);

		var stranger = await SignedInSessionAsync(client, factory);
		var response = await SendAsync(
			client,
			HttpMethod.Get,
			$"/payments/{payment.Id}/activity",
			stranger
		);

		Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
	}

	private sealed record PaymentPayload(Guid Id, string Token);

	private sealed record AccountPayload(Guid Id, bool IsDefault, bool SupportsSepaQr);

	private sealed record PayeePayload(string? Iban, string? HolderName, string? PayPalHandle);

	private sealed record PublicPayload(
		string Token,
		decimal Amount,
		string Status,
		PayeePayload? Payee
	);

	private sealed record ActivityPayload(string Kind, string? Method);
}
