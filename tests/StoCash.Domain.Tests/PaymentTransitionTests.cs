namespace StoCash.Domain.Tests;

public class PaymentTransitionTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static Payment CreatePayment(
		decimal amount = 10m,
		string currency = "EUR",
		TimeSpan? expiration = null
	) => Payment.Create(amount, currency, "PAYX7K29Q4M", Now, expiration ?? TimeSpan.FromHours(1));

	[Fact]
	public void TryMarkPaid_WithMatchingTokenAndNoAmount_TransitionsToPaid()
	{
		var payment = CreatePayment();

		var result = payment.TryMarkPaid(null, null, Now, Now);

		Assert.Equal(PaymentMatchResult.Matched, result);
		Assert.Equal(PaymentStatus.Paid, payment.Status);
		Assert.Equal(Now, payment.PaidAt);
	}

	[Fact]
	public void TryMarkPaid_WithMatchingAmountAndCurrency_TransitionsToPaid()
	{
		var payment = CreatePayment(amount: 42.50m, currency: "EUR");

		var result = payment.TryMarkPaid(42.50m, "eur", Now, Now);

		Assert.Equal(PaymentMatchResult.Matched, result);
		Assert.Equal(PaymentStatus.Paid, payment.Status);
	}

	[Fact]
	public void TryMarkPaid_WithAmountMismatch_StaysPending()
	{
		var payment = CreatePayment(amount: 42.50m, currency: "EUR");

		var result = payment.TryMarkPaid(10m, "EUR", Now, Now);

		Assert.Equal(PaymentMatchResult.AmountMismatch, result);
		Assert.Equal(PaymentStatus.Pending, payment.Status);
	}

	[Fact]
	public void TryMarkPaid_WithCurrencyMismatch_StaysPending()
	{
		var payment = CreatePayment(amount: 42.50m, currency: "EUR");

		var result = payment.TryMarkPaid(42.50m, "USD", Now, Now);

		Assert.Equal(PaymentMatchResult.CurrencyMismatch, result);
		Assert.Equal(PaymentStatus.Pending, payment.Status);
	}

	[Fact]
	public void TryMarkPaid_WhenAlreadyPaid_IsIdempotent()
	{
		var payment = CreatePayment();
		payment.TryMarkPaid(null, null, Now, Now);

		var secondResult = payment.TryMarkPaid(null, null, Now.AddMinutes(1), Now.AddMinutes(1));

		Assert.Equal(PaymentMatchResult.AlreadyPaid, secondResult);
		Assert.Equal(PaymentStatus.Paid, payment.Status);
		Assert.Equal(Now, payment.PaidAt);
	}

	[Fact]
	public void TryMarkPaid_AfterExpiry_TransitionsToExpiredAndDoesNotPay()
	{
		var payment = CreatePayment(expiration: TimeSpan.FromMinutes(30));
		var afterExpiry = Now.AddHours(1);

		var result = payment.TryMarkPaid(null, null, afterExpiry, afterExpiry);

		Assert.Equal(PaymentMatchResult.Expired, result);
		Assert.Equal(PaymentStatus.Expired, payment.Status);
		Assert.Null(payment.PaidAt);
	}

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
}
