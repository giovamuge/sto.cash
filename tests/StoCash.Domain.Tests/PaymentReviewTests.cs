namespace StoCash.Domain.Tests;

public class PaymentReviewTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static Payment CreatePayment(
		decimal amount = 10m,
		string currency = "EUR",
		TimeSpan? expiration = null
	) =>
		Payment.Create(
			Guid.NewGuid(),
			amount,
			currency,
			"PAYX7K29Q4M",
			Now,
			expiration ?? TimeSpan.FromHours(1)
		);

	[Fact]
	public void FlagForReview_OnPendingPayment_TransitionsToNeedsReview()
	{
		var payment = CreatePayment();

		var flagged = payment.FlagForReview(Now);

		Assert.True(flagged);
		Assert.Equal(PaymentStatus.NeedsReview, payment.Status);
	}

	[Fact]
	public void FlagForReview_AfterExpiry_TransitionsToExpiredInstead()
	{
		var payment = CreatePayment(expiration: TimeSpan.FromMinutes(30));

		var flagged = payment.FlagForReview(Now.AddHours(1));

		Assert.False(flagged);
		Assert.Equal(PaymentStatus.Expired, payment.Status);
	}

	[Fact]
	public void ConfirmPaid_OnNeedsReviewPayment_TransitionsToPaid()
	{
		var payment = CreatePayment();
		payment.FlagForReview(Now);

		var confirmed = payment.ConfirmPaid(Now);

		Assert.True(confirmed);
		Assert.Equal(PaymentStatus.Paid, payment.Status);
		Assert.Equal(Now, payment.PaidAt);
	}

	[Fact]
	public void ConfirmPaid_OnPendingPayment_ReturnsFalseAndDoesNotChangeStatus()
	{
		var payment = CreatePayment();

		var confirmed = payment.ConfirmPaid(Now);

		Assert.False(confirmed);
		Assert.Equal(PaymentStatus.Pending, payment.Status);
	}

	[Fact]
	public void DismissReview_OnNeedsReviewPayment_TransitionsBackToPending()
	{
		var payment = CreatePayment();
		payment.FlagForReview(Now);

		var dismissed = payment.DismissReview(Now);

		Assert.True(dismissed);
		Assert.Equal(PaymentStatus.Pending, payment.Status);
	}

	[Fact]
	public void DismissReview_OnPendingPayment_ReturnsFalseAndDoesNotChangeStatus()
	{
		var payment = CreatePayment();

		var dismissed = payment.DismissReview(Now);

		Assert.False(dismissed);
		Assert.Equal(PaymentStatus.Pending, payment.Status);
	}

	[Fact]
	public void FlagForReview_SentBeforeExpiry_FlagsAnExpiredRequestInsteadOfIgnoringIt()
	{
		var payment = CreatePayment(expiration: TimeSpan.FromMinutes(30));
		payment.FlagForReview(Now.AddHours(1));

		var flagged = payment.FlagForReview(Now.AddMinutes(20));

		Assert.True(flagged);
		Assert.Equal(PaymentStatus.NeedsReview, payment.Status);
	}
}
