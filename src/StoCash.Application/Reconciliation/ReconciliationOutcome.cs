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

	/// <summary>
	/// A payment matched, but the message was not something that may settle it
	/// on its own — a rejection, a debit, a fee, or an interpretation too weak
	/// to act on. It was flagged NeedsReview for manual confirmation instead of
	/// being paid or discarded.
	/// </summary>
	ReviewRequired,

	/// <summary>
	/// The message was confidently not a payment event at all (a balance
	/// notice, a service mail), so nothing was searched and nothing touched.
	/// </summary>
	NotATransaction,

	/// <summary>
	/// A payment with that token exists, but it belongs to a different account
	/// than the one the message was delivered to.
	///
	/// Distinct from <see cref="TokenNotFound"/> on purpose: a token is handed
	/// to the payer by design — it goes in the transfer reference and is
	/// rendered on /pay/{token} — so this is what someone forging a
	/// notification for a payment they owe looks like, and the logs should not
	/// confuse it with a typo.
	/// </summary>
	TokenOwnerMismatch,
}
