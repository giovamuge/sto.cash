namespace StoCash.Domain.Tests;

/// <summary>
/// A callback is owed when a payment that asked for one is settled — by a
/// notification or by hand — and never twice for one settlement. The other
/// events are in <see cref="PaymentEventQueueTests"/>.
/// </summary>
public class PaymentCallbackQueueTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static Payment Create(string? callbackUrl) =>
		Payment.Create(
			Guid.NewGuid(),
			10m,
			"EUR",
			"PAYX7K29Q4M",
			Now,
			TimeSpan.FromHours(1),
			callbackUrl: callbackUrl
		);

	[Fact]
	public void A_notification_that_settles_a_payment_with_a_callback_queues_it()
	{
		var payment = Create("https://example.com/paid");

		var result = payment.TryMarkPaid(10m, "EUR", Now);

		Assert.Equal(PaymentMatchResult.Matched, result);
		Assert.Equal(Payment.MaxCallbackAttempts, payment.CallbackAttemptsLeft);
	}

	[Fact]
	public void A_payment_without_a_callback_queues_nothing()
	{
		var payment = Create(null);

		payment.TryMarkPaid(10m, "EUR", Now);

		Assert.Equal(0, payment.CallbackAttemptsLeft);
	}

	[Fact]
	public void The_same_notification_again_queues_nothing_more()
	{
		var payment = Create("https://example.com/paid");
		payment.TryMarkPaid(10m, "EUR", Now);
		payment.ClaimCallbackAttempt();

		var again = payment.TryMarkPaid(10m, "EUR", Now);

		Assert.Equal(PaymentMatchResult.AlreadyPaid, again);
		Assert.Equal(Payment.MaxCallbackAttempts - 1, payment.CallbackAttemptsLeft);
	}

	[Fact]
	public void Only_an_owed_event_can_be_claimed_and_each_claim_uses_one()
	{
		var payment = Create("https://example.com/paid");
		Assert.False(payment.ClaimCallbackAttempt());

		payment.TryMarkPaid(10m, "EUR", Now);

		Assert.True(payment.ClaimCallbackAttempt());
		Assert.Equal(Payment.MaxCallbackAttempts - 1, payment.CallbackAttemptsLeft);
	}

	[Fact]
	public void Delivering_records_the_time_and_ends_the_attempts()
	{
		var payment = Create("https://example.com/paid");
		payment.TryMarkPaid(10m, "EUR", Now);

		payment.MarkCallbackNotified(Now.AddMinutes(1));

		Assert.Equal(Now.AddMinutes(1), payment.CallbackNotifiedAt);
		Assert.Equal(0, payment.CallbackAttemptsLeft);
		Assert.False(payment.ClaimCallbackAttempt());
	}
}
