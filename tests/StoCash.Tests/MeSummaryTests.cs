using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// What the console and the app count in their sidebar, in one small answer
/// instead of three full lists.
/// </summary>
public sealed class MeSummaryTests(StoCashHostFactory factory) : IClassFixture<StoCashHostFactory>
{
	private sealed record Summary(
		int Payments,
		Dictionary<string, int> PaymentsByStatus,
		int NeedingReview,
		int PayoutAccounts,
		int ConnectedMailboxes,
		Total[] ToCollect,
		Total[] Collected
	);

	private sealed record Total(string Currency, decimal Amount, int Count);

	[Fact]
	public async Task A_new_account_counts_nothing_and_still_names_every_status()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var summary = await ReadAsync(client, session);

		Assert.Equal(0, summary.Payments);
		Assert.Equal(0, summary.NeedingReview);
		Assert.Equal(0, summary.PayoutAccounts);
		Assert.Equal(0, summary.ConnectedMailboxes);
		Assert.Equal(
			["Expired", "Failed", "NeedsReview", "Paid", "Pending"],
			summary.PaymentsByStatus.Keys.Order()
		);
		Assert.All(summary.PaymentsByStatus.Values, count => Assert.Equal(0, count));
	}

	[Fact]
	public async Task It_counts_the_callers_own_payments_accounts_and_mailboxes_only()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var stranger = await SignedInSessionAsync(client, factory);

		var created = new List<Guid>();
		for (var amount = 1; amount <= 3; amount++)
		{
			var payment = await SendAsync(
				client,
				HttpMethod.Post,
				"/payments",
				session,
				new { amount, currency = "EUR" }
			);
			created.Add((await payment.Content.ReadFromJsonAsync<Created>())!.Id);
		}

		await SendAsync(client, HttpMethod.Post, $"/payments/{created[0]}/mark-paid", session);
		await SendAsync(
			client,
			HttpMethod.Post,
			"/payments",
			stranger,
			new { amount = 9, currency = "EUR" }
		);
		await SendAsync(
			client,
			HttpMethod.Post,
			"/payout-accounts",
			session,
			new { displayName = "Main", payPalHandle = "anna" }
		);
		await SendAsync(
			client,
			HttpMethod.Post,
			"/connected-mailboxes",
			session,
			new { address = "anna@gmail.com", provider = "Gmail" }
		);

		var summary = await ReadAsync(client, session);

		Assert.Equal(3, summary.Payments);
		Assert.Equal(2, summary.PaymentsByStatus["Pending"]);
		Assert.Equal(1, summary.PaymentsByStatus["Paid"]);
		Assert.Equal(1, summary.PayoutAccounts);
		Assert.Equal(1, summary.ConnectedMailboxes);
	}

	[Fact]
	public async Task It_adds_up_what_is_to_collect_and_collected_per_currency_without_mixing_them()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var stranger = await SignedInSessionAsync(client, factory);

		var ids = new List<Guid>();
		foreach (
			var (amount, currency) in new[]
			{
				(10m, "EUR"),
				(5.5m, "EUR"),
				(7m, "USD"),
				(3m, "EUR"),
			}
		)
		{
			var created = await SendAsync(
				client,
				HttpMethod.Post,
				"/payments",
				session,
				new { amount, currency }
			);
			ids.Add((await created.Content.ReadFromJsonAsync<Created>())!.Id);
		}

		await SendAsync(client, HttpMethod.Post, $"/payments/{ids[3]}/mark-paid", session);
		await SendAsync(
			client,
			HttpMethod.Post,
			"/payments",
			stranger,
			new { amount = 99, currency = "EUR" }
		);

		var summary = await ReadAsync(client, session);

		Assert.Equal([new Total("EUR", 15.5m, 2), new Total("USD", 7m, 1)], summary.ToCollect);
		Assert.Equal([new Total("EUR", 3m, 1)], summary.Collected);
	}

	[Fact]
	public async Task It_needs_a_signed_in_user_and_not_merely_an_api_key()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var anonymous = await client.GetAsync("/me/summary");
		Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

		var issued = await SendAsync(
			client,
			HttpMethod.Post,
			"/api-keys",
			session,
			new { name = "script" }
		);
		var key = (await issued.Content.ReadFromJsonAsync<Key>())!.Secret;
		var withKey = await SendAsync(client, HttpMethod.Get, "/me/summary", key);
		Assert.Equal(HttpStatusCode.Forbidden, withKey.StatusCode);
	}

	private static async Task<Summary> ReadAsync(HttpClient client, string session)
	{
		var response = await SendAsync(client, HttpMethod.Get, "/me/summary", session);
		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		return (await response.Content.ReadFromJsonAsync<Summary>())!;
	}

	private sealed record Created(Guid Id);

	private sealed record Key(string Secret);
}
