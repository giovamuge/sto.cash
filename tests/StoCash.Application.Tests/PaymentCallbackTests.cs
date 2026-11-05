using System.Net;

namespace StoCash.Application.Tests;

/// <summary>
/// The callback, end to end: reconciling queues it, delivering calls the
/// integrator after the batch, never inside the message that settled the
/// payment. How it is signed is <see cref="PaymentCallbackSigningTests"/>; how
/// it is retried and shared out is <see cref="PaymentCallbackDeliveryTests"/>.
/// </summary>
public class PaymentCallbackTests
{
	[Fact]
	public async Task Reconciling_only_queues_the_callback_it_does_not_call_the_integrator()
	{
		await using var fixture = await CallbackFixture.CreateAsync();
		var owner = await fixture.AddOwnerAsync();
		var payment = await fixture.CreatePaymentAsync(owner, "https://example.com/paid");

		await fixture.Service.ReconcileAsync(fixture.NotificationFor(payment), owner);

		Assert.Empty(fixture.Callbacks.Requests);
		var stored = await fixture.Context.Payments.FindAsync(payment.Id);
		Assert.Equal(Payment.MaxCallbackAttempts, stored!.CallbackAttemptsLeft);
	}

	[Fact]
	public async Task Delivering_calls_the_registered_url_with_placeholders_filled()
	{
		await using var fixture = await CallbackFixture.CreateAsync();
		var owner = await fixture.AddOwnerAsync();
		var payment = await fixture.CreatePaymentAsync(
			owner,
			"https://example.com/paid?token={token}&amount={amount}&secret=s3cr3t"
		);

		await fixture.ReconcileAndDeliverAsync(payment, owner);

		var request = Assert.Single(fixture.Callbacks.Requests);
		var url = request.RequestUri!.ToString();

		Assert.Contains($"token={payment.Token}", url, StringComparison.Ordinal);
		Assert.Contains("amount=42.50", url, StringComparison.Ordinal);
		Assert.Contains("secret=s3cr3t", url, StringComparison.Ordinal);
	}

	[Fact]
	public async Task A_payment_without_a_callback_url_queues_and_calls_nothing()
	{
		await using var fixture = await CallbackFixture.CreateAsync();
		var owner = await fixture.AddOwnerAsync();
		var payment = await fixture.CreatePaymentAsync(owner, null);

		await fixture.ReconcileAndDeliverAsync(payment, owner);

		Assert.Empty(fixture.Callbacks.Requests);
		var stored = await fixture.Context.Payments.FindAsync(payment.Id);
		Assert.Equal(0, stored!.CallbackAttemptsLeft);
	}

	/// <summary>
	/// Ingestion is idempotent by design and the same notification can arrive
	/// twice. The second pass reports AlreadyPaid, and must not queue the
	/// integrator again — a duplicate "you were paid" is worse than none.
	/// </summary>
	[Fact]
	public async Task A_replayed_notification_does_not_call_the_url_twice()
	{
		await using var fixture = await CallbackFixture.CreateAsync();
		var owner = await fixture.AddOwnerAsync();
		var payment = await fixture.CreatePaymentAsync(
			owner,
			"https://example.com/paid?token={token}"
		);
		var notification = fixture.NotificationFor(payment);

		await fixture.Service.ReconcileAsync(notification, owner);
		await fixture.Delivery.DeliverPendingAsync();
		var second = await fixture.Service.ReconcileAsync(notification, owner);
		await fixture.Delivery.DeliverPendingAsync();

		Assert.Equal(ReconciliationOutcome.AlreadyPaid, second.Outcome);
		Assert.Single(fixture.Callbacks.Requests);
	}

	[Fact]
	public async Task A_successful_delivery_is_recorded_on_the_payment()
	{
		await using var fixture = await CallbackFixture.CreateAsync();
		var owner = await fixture.AddOwnerAsync();
		var payment = await fixture.CreatePaymentAsync(owner, "https://example.com/paid");

		await fixture.ReconcileAndDeliverAsync(payment, owner);

		var stored = await fixture.Context.Payments.FindAsync(payment.Id);
		Assert.Equal(fixture.Time.GetUtcNow(), stored!.CallbackNotifiedAt);
	}

	/// <summary>
	/// The money arrived regardless of whether the integrator's server was up,
	/// so a failed call must never undo or block the reconciliation.
	/// </summary>
	[Fact]
	public async Task A_failing_delivery_still_leaves_the_payment_paid()
	{
		await using var fixture = await CallbackFixture.CreateAsync(
			HttpStatusCode.InternalServerError
		);
		var owner = await fixture.AddOwnerAsync();
		var payment = await fixture.CreatePaymentAsync(owner, "https://example.com/paid");

		var result = await fixture.Service.ReconcileAsync(fixture.NotificationFor(payment), owner);
		await fixture.Delivery.DeliverPendingAsync();

		Assert.Equal(ReconciliationOutcome.Matched, result.Outcome);
		var stored = await fixture.Context.Payments.FindAsync(payment.Id);
		Assert.Equal(PaymentStatus.Paid, stored!.Status);
		Assert.Null(stored.CallbackNotifiedAt);
	}
}
