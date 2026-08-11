namespace StoCash.Domain.Payments;

public enum PaymentStatus
{
	Pending,
	Paid,
	Failed,
	Expired,

	/// <summary>
	/// A fallback reconciliation signal (IBAN or amount+currency match)
	/// found more than one plausible pending payment, so the match was
	/// intentionally left for manual confirmation instead of guessed.
	/// </summary>
	NeedsReview,
}
