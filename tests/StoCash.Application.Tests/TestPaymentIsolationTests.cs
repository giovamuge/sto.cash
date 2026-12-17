namespace StoCash.Application.Tests;

/// <summary>
/// A test payment is invisible to everything that acts on money: a real
/// notification carrying its token settles nothing, and the expiry sweep
/// leaves it to the integrator.
/// </summary>
public class TestPaymentIsolationTests
{
	[Fact]
	public async Task A_notification_with_a_test_payments_token_settles_nothing()
	{
		await using var fixture = await CallbackFixture.CreateAsync();
		var owner = await fixture.AddOwnerAsync();
		var payment = await fixture.Payments.CreateAsync(owner, 42.50m, "EUR", test: true);

		var result = await fixture.Service.ReconcileAsync(fixture.NotificationFor(payment), owner);

		Assert.Equal(ReconciliationOutcome.TokenNotFound, result.Outcome);
		fixture.Context.ChangeTracker.Clear();
		var stored = await fixture.Payments.GetAsync(owner, payment.Id, test: true);
		Assert.Equal(PaymentStatus.Pending, stored!.Status);
	}

	[Fact]
	public async Task The_expiry_sweep_leaves_test_payments_alone()
	{
		await using var fixture = await CallbackFixture.CreateAsync();
		var owner = await fixture.AddOwnerAsync();
		await fixture.Payments.CreateAsync(owner, 42.50m, "EUR", test: true);
		fixture.Time.Advance(TimeSpan.FromHours(2));

		Assert.Equal(0, await fixture.Payments.ExpireOverdueAsync());
	}
}
