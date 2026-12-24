namespace StoCash.Domain.Tests;

/// <summary>
/// Which event a payment owes its integrator after each transition: the
/// latest one, numbered so a retry keeps its id and news gets a new one.
/// </summary>
public class PaymentEventQueueTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static Payment Create(string? callbackUrl = "https://example.com/hook") =>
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
	public void A_flag_for_review_owes_needs_review()
	{
		var payment = Create();

		payment.FlagForReview(Now);

		Assert.Equal(PaymentEventType.NeedsReview, payment.CallbackEvent);
		Assert.Equal(1, payment.CallbackSequence);
		Assert.Equal(Payment.MaxCallbackAttempts, payment.CallbackAttemptsLeft);
	}

	[Fact]
	public void Confirming_a_review_owes_paid_as_the_next_event()
	{
		var payment = Create();
		payment.FlagForReview(Now);

		payment.ConfirmPaid(Now.AddMinutes(5));

		Assert.Equal(PaymentEventType.Paid, payment.CallbackEvent);
		Assert.Equal(2, payment.CallbackSequence);
		Assert.Equal(Now.AddMinutes(5), payment.CallbackQueuedAt);
	}

	[Fact]
	public void Settling_by_hand_owes_paid()
	{
		var payment = Create();

		payment.MarkPaidManually(Now);

		Assert.Equal(PaymentEventType.Paid, payment.CallbackEvent);
	}

	[Fact]
	public void Dismissing_a_review_in_time_owes_nothing_any_more()
	{
		var payment = Create();
		payment.FlagForReview(Now);

		payment.DismissReview(Now);

		Assert.Equal(0, payment.CallbackAttemptsLeft);
		Assert.False(payment.ClaimCallbackAttempt());
	}

	[Fact]
	public void Dismissing_a_review_after_the_deadline_owes_expired()
	{
		var payment = Create();
		payment.FlagForReview(Now);

		payment.DismissReview(Now.AddHours(2));

		Assert.Equal(PaymentStatus.Expired, payment.Status);
		Assert.Equal(PaymentEventType.Expired, payment.CallbackEvent);
	}

	[Fact]
	public void A_late_notification_expires_a_pending_payment_once()
	{
		var payment = Create();

		payment.TryMarkPaid(10m, "EUR", Now.AddHours(2));
		payment.TryMarkPaid(10m, "EUR", Now.AddHours(3));

		Assert.Equal(PaymentEventType.Expired, payment.CallbackEvent);
		Assert.Equal(1, payment.CallbackSequence);
	}

	[Fact]
	public void Without_a_callback_url_nothing_is_owed()
	{
		var payment = Create(null);

		payment.FlagForReview(Now);
		payment.ConfirmPaid(Now);

		Assert.Null(payment.CallbackEvent);
		Assert.False(payment.ClaimCallbackAttempt());
	}
}
