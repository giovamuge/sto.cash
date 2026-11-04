using System.Net;
using Microsoft.EntityFrameworkCore;

namespace StoCash.Application.Tests;

/// <summary>
/// What happens to a callback that is owed: tried again by the next runs while
/// attempts last, never by two deliverers at once, and not for ever.
/// </summary>
public class PaymentCallbackDeliveryTests
{
	[Fact]
	public async Task A_failed_delivery_is_tried_again_by_the_next_run()
	{
		await using var fixture = await CallbackFixture.CreateAsync(
			HttpStatusCode.InternalServerError
		);
		var owner = await fixture.AddOwnerAsync();
		var payment = await fixture.CreatePaymentAsync(owner, "https://example.com/paid");
		await fixture.Service.ReconcileAsync(fixture.NotificationFor(payment), owner);

		await fixture.Delivery.DeliverPendingAsync();
		await fixture.Delivery.DeliverPendingAsync();

		Assert.Equal(2, fixture.Callbacks.Requests.Count);
		Assert.Equal(Payment.MaxCallbackAttempts - 2, await AttemptsLeftAsync(fixture, payment));
	}

	[Fact]
	public async Task Retries_stop_when_the_attempts_are_used_up()
	{
		await using var fixture = await CallbackFixture.CreateAsync(
			HttpStatusCode.InternalServerError
		);
		var owner = await fixture.AddOwnerAsync();
		var payment = await fixture.CreatePaymentAsync(owner, "https://example.com/paid");
		await fixture.Service.ReconcileAsync(fixture.NotificationFor(payment), owner);

		for (var run = 0; run < Payment.MaxCallbackAttempts + 5; run++)
		{
			await fixture.Delivery.DeliverPendingAsync();
		}

		Assert.Equal(Payment.MaxCallbackAttempts, fixture.Callbacks.Requests.Count);
		Assert.Equal(0, await AttemptsLeftAsync(fixture, payment));
	}

	[Fact]
	public async Task Once_delivered_it_is_never_called_again()
	{
		await using var fixture = await CallbackFixture.CreateAsync();
		var owner = await fixture.AddOwnerAsync();
		var payment = await fixture.CreatePaymentAsync(owner, "https://example.com/paid");

		await fixture.ReconcileAndDeliverAsync(payment, owner);
		await fixture.Delivery.DeliverPendingAsync();
		await fixture.Delivery.DeliverPendingAsync();

		Assert.Single(fixture.Callbacks.Requests);
	}

	/// <summary>
	/// The API's relay path and the worker's run can both find the same callback
	/// owed. Only the one that saves its claim first may call: the other read the
	/// row before the claim and loses it.
	/// </summary>
	[Fact]
	public async Task Two_deliverers_that_read_the_same_row_do_not_both_call()
	{
		await using var fixture = await CallbackFixture.CreateAsync();
		var owner = await fixture.AddOwnerAsync();
		var payment = await fixture.CreatePaymentAsync(owner, "https://example.com/paid");
		await fixture.Service.ReconcileAsync(fixture.NotificationFor(payment), owner);

		var otherContext = fixture.OtherContext();
		var staleCopy = await otherContext.Payments.SingleAsync(p => p.Id == payment.Id);
		var other = fixture.Deliverer(otherContext);

		await fixture.Delivery.DeliverAsync(payment.Id);
		var delivered = await other.DeliverAsync(staleCopy.Id);

		Assert.False(delivered);
		Assert.Single(fixture.Callbacks.Requests);
	}

	[Fact]
	public async Task A_delivery_costs_the_tracker_nothing_afterwards()
	{
		await using var fixture = await CallbackFixture.CreateAsync();
		var owner = await fixture.AddOwnerAsync();
		var payment = await fixture.CreatePaymentAsync(owner, "https://example.com/paid");
		await fixture.Service.ReconcileAsync(fixture.NotificationFor(payment), owner);
		fixture.Context.ChangeTracker.Clear();

		await fixture.Delivery.DeliverPendingAsync();

		Assert.Empty(fixture.Context.ChangeTracker.Entries());
	}

	private static async Task<int> AttemptsLeftAsync(CallbackFixture fixture, Payment payment) =>
		await fixture
			.Context.Payments.AsNoTracking()
			.Where(candidate => candidate.Id == payment.Id)
			.Select(candidate => candidate.CallbackAttemptsLeft)
			.SingleAsync();
}
