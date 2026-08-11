namespace StoCash.Domain.Payments;

/// <summary>
/// Why <see cref="Payment.TryMarkPaid"/> did or did not transition a payment.
/// Returned rather than thrown: a mismatched notification is an expected
/// outcome of reconciliation, not an exceptional condition.
/// </summary>
public enum PaymentMatchResult
{
	Matched,
	AlreadyPaid,
	AmountMismatch,
	CurrencyMismatch,
	Expired,
	NotPending,
}
