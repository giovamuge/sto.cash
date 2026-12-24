using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// A payment code through the real host: the owner defines it, an anonymous
/// visitor opens sto.cash/{slug}/{code} and gets a payer page, and nothing in
/// the visitor's request can change the price.
/// </summary>
public sealed partial class PaymentCodeFlowTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	private static string UniqueSlug() => $"c{Guid.NewGuid():N}"[..20];

	private async Task<(HttpClient Client, string Session, string Slug)> PublishAsync()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var account = await SendAsync(
			client,
			HttpMethod.Post,
			"/payout-accounts",
			session,
			new
			{
				displayName = "Conto",
				iban = "IT60X0542811101000000123456",
				holderName = "Anna Rossi",
			}
		);
		var accountId = (await account.Content.ReadFromJsonAsync<IdPayload>())!.Id;
		var slug = UniqueSlug();
		var saved = await SendAsync(
			client,
			HttpMethod.Put,
			"/profile",
			session,
			new
			{
				slug,
				displayName = "Anna Rossi",
				payoutAccountIds = new[] { accountId },
			}
		);
		saved.EnsureSuccessStatusCode();
		return (client, session, slug);
	}

	[Fact]
	public async Task A_visitor_pays_the_code_price_whatever_the_link_says()
	{
		var (client, session, slug) = await PublishAsync();
		var created = await SendAsync(
			client,
			HttpMethod.Post,
			"/payment-codes",
			session,
			new
			{
				code = "corso25",
				title = "Quota corso",
				amount = 25m,
				currency = "EUR",
				maxQuantity = 2,
			}
		);
		Assert.Equal(HttpStatusCode.Created, created.StatusCode);

		var view = await client.GetFromJsonAsync<CodePayload>($"/u/{slug}/codes/corso25");
		Assert.Equal("CORSO25", view!.Code);
		Assert.Equal(25m, view.Amount);

		var requested = await client.PostAsJsonAsync(
			$"/u/{slug}/codes/CORSO25/payments",
			new
			{
				reference = "ORD1",
				name = "Mario",
				quantity = 2,
				amount = 1m,
			}
		);
		Assert.Equal(HttpStatusCode.OK, requested.StatusCode);
		var token = (await requested.Content.ReadFromJsonAsync<TokenPayload>())!.Token;

		var payment = await client.GetFromJsonAsync<PaymentPayload>($"/pay/{token}");
		Assert.Equal(50m, payment!.Amount);
	}

	private sealed record IdPayload(Guid Id);

	private sealed record CodePayload(string Code, decimal Amount);

	private sealed record TokenPayload(string Token);

	private sealed record PaymentPayload(decimal Amount);
}
