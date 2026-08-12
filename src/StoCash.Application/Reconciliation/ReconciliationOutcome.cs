namespace StoCash.Application.Reconciliation;

public enum ReconciliationOutcome
{
	TokenNotFound,
	Matched,
	AlreadyPaid,
	AmountMismatch,
	CurrencyMismatch,
	Expired,
	NotPending,

	/// <summary>
	/// More than one pending payment matched a tokenless fallback signal;
	/// all of them were flagged NeedsReview.
	/// </summary>
	Ambiguous,

	/// <summary>No pending payment matched a tokenless fallback signal at all.</summary>
	NoCandidateFound,

	/// <summary>
	/// The message carried no token and came from a sender no configured
	/// source claims, so there is no account to attribute it to. The fallback
	/// tiers are not attempted: searching every customer's payments by amount
	/// is exactly the cross-account confirmation this scoping exists to
	/// prevent. Worth surfacing in logs — it usually means a source is
	/// missing or its sender pattern is wrong.
	/// </summary>
	SenderNotAttributable,
}
