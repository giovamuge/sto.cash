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
}
