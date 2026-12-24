using System.Net;
using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

public sealed class PublicCheckoutTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	/// <summary>
	/// Hosted checkout: the payer page leads back to the integrator's site,
	/// to the cancel URL while nothing has arrived and to the success URL
	/// once it has.
	/// </summary>
	[Fact]
	public async Task A_checkout_payment_leads_the_payer_back_to_the_site()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var created = await SendAsync(
			client,
			HttpMethod.Post,
			"/payments",
			session,
			new
			{
				amount = 15m,
				currency = "EUR",
				successUrl = "https://shop.example/thanks",
				cancelUrl = "https://shop.example/cart",
			}
		);
		var payment = (await created.Content.ReadFromJsonAsync<PaymentPayload>())!;

		var waiting = await client.GetFromJsonAsync<PublicPayload>($"/pay/{payment.Token}");
		Assert.Equal("https://shop.example/cart", waiting!.ReturnUrl);

		(
			await SendAsync(client, HttpMethod.Post, $"/payments/{payment.Id}/mark-paid", session)
		).EnsureSuccessStatusCode();

		var paid = await client.GetFromJsonAsync<PublicPayload>($"/pay/{payment.Token}");
		Assert.Equal("https://shop.example/thanks", paid!.ReturnUrl);
	}

	[Fact]
	public async Task A_return_url_that_is_not_a_web_address_is_refused()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		var response = await SendAsync(
			client,
			HttpMethod.Post,
			"/payments",
			session,
			new
			{
				amount = 15m,
				currency = "EUR",
				successUrl = "javascript:alert(1)",
			}
		);

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
	}

	private sealed record PaymentPayload(Guid Id, string Token);

	private sealed record PublicPayload(string? ReturnUrl);
}
