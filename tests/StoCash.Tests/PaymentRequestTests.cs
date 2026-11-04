using System.Net.Http.Json;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// A request as the console creates it: a reason the payer reads, and a list
/// the owner reads newest first.
/// </summary>
public sealed class PaymentRequestTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	[Fact]
	public async Task The_description_reaches_the_payer_page()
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
				amount = 60m,
				currency = "EUR",
				description = "Regalo per Giorgio",
			}
		);
		created.EnsureSuccessStatusCode();
		var payment = (await created.Content.ReadFromJsonAsync<PaymentPayload>())!;

		var view = await client.GetFromJsonAsync<PaymentPayload>($"/pay/{payment.Token}");

		Assert.Equal("Regalo per Giorgio", view!.Description);
	}

	[Fact]
	public async Task The_list_puts_the_newest_request_first()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);

		foreach (var description in new[] { "first", "second", "third" })
		{
			var response = await SendAsync(
				client,
				HttpMethod.Post,
				"/payments",
				session,
				new
				{
					amount = 10m,
					currency = "EUR",
					description,
				}
			);
			response.EnsureSuccessStatusCode();
		}

		var list = await SendAsync(client, HttpMethod.Get, "/payments", session);
		var payments = (await list.Content.ReadFromJsonAsync<List<PaymentPayload>>())!;

		Assert.Equal(["third", "second", "first"], payments.Select(item => item.Description));
	}

	private sealed record PaymentPayload(Guid Id, string Token, string? Description);
}
