using System.Net;
using System.Net.Http.Json;
using StoCash.Domain.Payments;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// The payer's page can be opened by anyone holding a token, and every open is
/// a row. Past a fixed number per payment the rest are dropped, quietly: the
/// payer gets the same answer and the owner's activity stays readable.
/// </summary>
public sealed class PublicEventCapTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	private sealed record Created(Guid Id, string Token);

	private sealed record Activity(string Kind);

	[Fact]
	public async Task A_payment_keeps_no_more_than_its_cap_of_events_and_the_payer_cannot_tell()
	{
		var client = factory.CreateClient();
		var session = await SignedInSessionAsync(client, factory);
		var created = await SendAsync(
			client,
			HttpMethod.Post,
			"/payments",
			session,
			new { amount = 5, currency = "EUR" }
		);
		var payment = (await created.Content.ReadFromJsonAsync<Created>())!;

		for (var i = 0; i < PaymentLinkEvent.MaxPerPayment + 10; i++)
		{
			var recorded = await client.PostAsJsonAsync(
				$"/pay/{payment.Token}/events",
				new { kind = "Opened" }
			);
			Assert.Equal(HttpStatusCode.NoContent, recorded.StatusCode);
		}

		var activity = await SendAsync(
			client,
			HttpMethod.Get,
			$"/payments/{payment.Id}/activity",
			session
		);
		var events = (await activity.Content.ReadFromJsonAsync<List<Activity>>())!;

		Assert.Equal(PaymentLinkEvent.MaxPerPayment, events.Count);
	}
}
