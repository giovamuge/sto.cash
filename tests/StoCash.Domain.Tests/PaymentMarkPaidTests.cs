namespace StoCash.Domain.Tests;

public class PaymentMarkPaidTests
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
	public void TryMarkPaid_WithMatchingTokenAndNoAmount_TransitionsToPaid()
	{
		var payment = CreatePayment();

		var result = payment.TryMarkPaid(null, null, Now);

		Assert.Equal(PaymentMatchResult.Matched, result);
		Assert.Equal(PaymentStatus.Paid, payment.Status);
		Assert.Equal(Now, payment.PaidAt);
	}

	[Fact]
	public void TryMarkPaid_WithMatchingAmountAndCurrency_TransitionsToPaid()
	{
		var payment = CreatePayment(amount: 42.50m, currency: "EUR");

		var result = payment.TryMarkPaid(42.50m, "eur", Now);

		Assert.Equal(PaymentMatchResult.Matched, result);
		Assert.Equal(PaymentStatus.Paid, payment.Status);
	}

	[Fact]
	public void TryMarkPaid_WithAmountMismatch_StaysPending()
	{
		var payment = CreatePayment(amount: 42.50m, currency: "EUR");

		var result = payment.TryMarkPaid(10m, "EUR", Now);

		Assert.Equal(PaymentMatchResult.AmountMismatch, result);
		Assert.Equal(PaymentStatus.Pending, payment.Status);
	}

	[Fact]
	public void TryMarkPaid_WithCurrencyMismatch_StaysPending()
	{
		var payment = CreatePayment(amount: 42.50m, currency: "EUR");

		var result = payment.TryMarkPaid(42.50m, "USD", Now);

		Assert.Equal(PaymentMatchResult.CurrencyMismatch, result);
		Assert.Equal(PaymentStatus.Pending, payment.Status);
	}

	[Fact]
	public void TryMarkPaid_WhenAlreadyPaid_IsIdempotent()
	{
		var payment = CreatePayment();
		payment.TryMarkPaid(null, null, Now);

		var secondResult = payment.TryMarkPaid(null, null, Now.AddMinutes(1));

		Assert.Equal(PaymentMatchResult.AlreadyPaid, secondResult);
		Assert.Equal(PaymentStatus.Paid, payment.Status);
		Assert.Equal(Now, payment.PaidAt);
	}

	[Fact]
	public void TryMarkPaid_AfterExpiry_TransitionsToExpiredAndDoesNotPay()
	{
		var payment = CreatePayment(expiration: TimeSpan.FromMinutes(30));
		var afterExpiry = Now.AddHours(1);

		var result = payment.TryMarkPaid(null, null, afterExpiry);

		Assert.Equal(PaymentMatchResult.Expired, result);
		Assert.Equal(PaymentStatus.Expired, payment.Status);
		Assert.Null(payment.PaidAt);
	}

	/// <summary>
	/// The owner's rule: the bank's notification decides. Money sent before
	/// the deadline settles the request however late it was processed, even
	/// once the request has been marked Expired.
	/// </summary>
	[Fact]
	public void TryMarkPaid_SentBeforeExpiry_SettlesEvenAfterTheRequestWasMarkedExpired()
	{
		var payment = CreatePayment(expiration: TimeSpan.FromMinutes(30));
		Assert.Equal(PaymentMatchResult.Expired, payment.TryMarkPaid(null, null, Now.AddHours(1)));

		var result = payment.TryMarkPaid(null, null, Now.AddMinutes(20));

		Assert.Equal(PaymentMatchResult.Matched, result);
		Assert.Equal(PaymentStatus.Paid, payment.Status);
		Assert.Equal(Now.AddMinutes(20), payment.PaidAt);
	}
}
