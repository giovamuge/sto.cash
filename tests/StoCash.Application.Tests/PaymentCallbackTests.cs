using System.Net;

namespace StoCash.Application.Tests;

/// <summary>
/// The callback firing on reconciliation, end to end through
/// <see cref="ReconciliationService"/>. How it is signed is
/// <see cref="PaymentCallbackSigningTests"/>.
/// </summary>
public class PaymentCallbackTests
{
	[Fact]
	public async Task Reconciling_calls_the_registered_url_with_placeholders_filled()
	{
		await using var fixture = await CallbackFixture.CreateAsync();
		var owner = await fixture.AddOwnerAsync();

		var payment = await fixture.CreatePaymentAsync(
			owner,
			"https://example.com/paid?token={token}&amount={amount}&secret=s3cr3t"
		);

		await fixture.Service.ReconcileAsync(fixture.NotificationFor(payment), owner);

		var request = Assert.Single(fixture.Callbacks.Requests);
		var url = request.RequestUri!.ToString();

		Assert.Contains($"token={payment.Token}", url, StringComparison.Ordinal);
		Assert.Contains("amount=42.50", url, StringComparison.Ordinal);
		Assert.Contains("secret=s3cr3t", url, StringComparison.Ordinal);
	}

	[Fact]
	public async Task A_payment_without_a_callback_url_calls_nothing()
	{
		await using var fixture = await CallbackFixture.CreateAsync();
		var owner = await fixture.AddOwnerAsync();

		var payment = await fixture.CreatePaymentAsync(owner, null);

		await fixture.Service.ReconcileAsync(fixture.NotificationFor(payment), owner);

		Assert.Empty(fixture.Callbacks.Requests);
	}

	/// <summary>
	/// Ingestion is idempotent by design and the same notification can arrive
	/// twice. The second pass reports AlreadyPaid, and must not call the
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
		var second = await fixture.Service.ReconcileAsync(notification, owner);

		Assert.Equal(ReconciliationOutcome.AlreadyPaid, second.Outcome);
		Assert.Single(fixture.Callbacks.Requests);
	}

	[Fact]
	public async Task A_successful_call_is_recorded_on_the_payment()
	{
		await using var fixture = await CallbackFixture.CreateAsync();
		var owner = await fixture.AddOwnerAsync();

		var payment = await fixture.CreatePaymentAsync(owner, "https://example.com/paid");

		await fixture.Service.ReconcileAsync(fixture.NotificationFor(payment), owner);

		var stored = await fixture.Context.Payments.FindAsync(payment.Id);
		Assert.Equal(fixture.Time.GetUtcNow(), stored!.CallbackNotifiedAt);
	}

	/// <summary>
	/// The money arrived regardless of whether the integrator's server was up,
	/// so a failed call must never undo or block the reconciliation.
	/// </summary>
	[Fact]
	public async Task A_failing_call_still_leaves_the_payment_paid()
	{
		await using var fixture = await CallbackFixture.CreateAsync(
			HttpStatusCode.InternalServerError
		);
		var owner = await fixture.AddOwnerAsync();

		var payment = await fixture.CreatePaymentAsync(owner, "https://example.com/paid");
		var result = await fixture.Service.ReconcileAsync(fixture.NotificationFor(payment), owner);

		Assert.Equal(ReconciliationOutcome.Matched, result.Outcome);

		var stored = await fixture.Context.Payments.FindAsync(payment.Id);
		Assert.Equal(PaymentStatus.Paid, stored!.Status);
		Assert.Null(stored.CallbackNotifiedAt);
	}
}
