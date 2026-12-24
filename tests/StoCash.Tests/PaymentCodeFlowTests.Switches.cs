using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>A switched-off code: whether switched off later or created that way.</summary>
public sealed partial class PaymentCodeFlowTests
{
	[Fact]
	public async Task A_switched_off_code_takes_no_payments()
	{
		var (client, session, slug) = await PublishAsync();
		var created = await SendAsync(
			client,
			HttpMethod.Post,
			"/payment-codes",
			session,
			new
			{
				code = "CENA",
				title = "Cena",
				amount = 30m,
				currency = "EUR",
			}
		);
		var id = (await created.Content.ReadFromJsonAsync<IdPayload>())!.Id;
		var off = await SendAsync(
			client,
			HttpMethod.Put,
			$"/payment-codes/{id}",
			session,
			new
			{
				code = "CENA",
				title = "Cena",
				amount = 30m,
				currency = "EUR",
				isActive = false,
			}
		);
		off.EnsureSuccessStatusCode();

		var refused = await client.PostAsJsonAsync($"/u/{slug}/codes/CENA/payments", new { });

		Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
	}

	[Fact]
	public async Task A_code_created_switched_off_takes_no_payments_from_the_start()
	{
		var (client, session, slug) = await PublishAsync();
		var created = await SendAsync(
			client,
			HttpMethod.Post,
			"/payment-codes",
			session,
			new
			{
				code = "BOZZA",
				title = "Bozza",
				amount = 10m,
				currency = "EUR",
				isActive = false,
			}
		);
		created.EnsureSuccessStatusCode();

		var refused = await client.PostAsJsonAsync($"/u/{slug}/codes/BOZZA/payments", new { });

		Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
	}
}
