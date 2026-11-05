namespace StoCash.Domain.Tests;

/// <summary>
/// A callback is owed only when the notification itself settled a payment that
/// asked for one — never because of how a payment was settled by hand, and
/// never twice.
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
	public void Settling_by_hand_queues_nothing()
	{
		var viaReview = Create("https://example.com/paid");
		viaReview.FlagForReview(Now);
		viaReview.ConfirmPaid(Now);

		var manual = Create("https://example.com/paid");
		manual.MarkPaidManually(Now);

		Assert.Equal(0, viaReview.CallbackAttemptsLeft);
		Assert.Equal(0, manual.CallbackAttemptsLeft);
	}

	[Fact]
	public void Only_a_paid_payment_with_attempts_left_can_be_claimed_and_each_claim_uses_one()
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
