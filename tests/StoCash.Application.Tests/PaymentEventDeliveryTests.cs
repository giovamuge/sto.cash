using System.Net;
using System.Text.Json;
using StoCash.Application.Webhooks;
using StoCash.Domain.Webhooks;

namespace StoCash.Application.Tests;

/// <summary>
/// What an integrator receives: a POST naming the event, with the payment and
/// its labels in the body, and the same event id on every retry.
/// </summary>
public class PaymentEventDeliveryTests
{
	[Fact]
	public async Task A_settled_payment_is_posted_as_payment_paid()
	{
		await using var fixture = await CallbackFixture.CreateAsync();
		var owner = await fixture.AddOwnerAsync();
		var payment = await fixture.CreatePaymentAsync(owner, "https://example.com/hook?e={event}");

		await fixture.ReconcileAndDeliverAsync(payment, owner);

		var request = Assert.Single(fixture.Callbacks.Requests);
		Assert.Equal(HttpMethod.Post, request.Method);
		Assert.Equal("https://example.com/hook?e=payment.paid", request.RequestUri!.ToString());
		Assert.Equal(
			PaymentEventNames.Paid,
			request.Headers.GetValues(PaymentCallbackNotifier.EventHeader).Single()
		);

		using var body = JsonDocument.Parse(fixture.Callbacks.LastBody!);
		Assert.Equal(PaymentEventNames.Paid, body.RootElement.GetProperty("type").GetString());
		Assert.Equal($"evt_{payment.Id:N}_1", body.RootElement.GetProperty("id").GetString());
		var data = body.RootElement.GetProperty("data");
		Assert.Equal(payment.Id, data.GetProperty("id").GetGuid());
		Assert.Equal("Paid", data.GetProperty("status").GetString());
		Assert.Equal(42.50m, data.GetProperty("amount").GetDecimal());
	}

	[Fact]
	public async Task A_retry_carries_the_same_event_id()
	{
		await using var fixture = await CallbackFixture.CreateAsync(
			HttpStatusCode.InternalServerError
		);
		var owner = await fixture.AddOwnerAsync();
		var payment = await fixture.CreatePaymentAsync(owner, "https://example.com/hook");

		await fixture.ReconcileAndDeliverAsync(payment, owner);
		fixture.Callbacks.Status = HttpStatusCode.OK;
		await fixture.Delivery.DeliverPendingAsync();

		Assert.Equal(2, fixture.Callbacks.Requests.Count);
		var ids = fixture
			.Callbacks.Requests.Select(request =>
				request.Headers.GetValues(PaymentCallbackNotifier.EventIdHeader).Single()
			)
			.Distinct();
		Assert.Single(ids);
	}

	[Fact]
	public async Task Expiring_overdue_payments_posts_payment_expired_for_those_with_a_callback()
	{
		await using var fixture = await CallbackFixture.CreateAsync();
		var owner = await fixture.AddOwnerAsync();
		var hooked = await fixture.CreatePaymentAsync(owner, "https://example.com/hook");
		await fixture.CreatePaymentAsync(owner, null);
		fixture.Time.Advance(TimeSpan.FromHours(2));

		Assert.Equal(2, await fixture.Payments.ExpireOverdueAsync());
		fixture.Context.ChangeTracker.Clear();
		await fixture.Delivery.DeliverPendingAsync();

		Assert.Single(fixture.Callbacks.Requests);
		using var body = JsonDocument.Parse(fixture.Callbacks.LastBody!);
		Assert.Equal(PaymentEventNames.Expired, body.RootElement.GetProperty("type").GetString());
		Assert.Equal(hooked.Id, body.RootElement.GetProperty("data").GetProperty("id").GetGuid());
	}
}
