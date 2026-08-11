namespace StoCash.Domain.Payments;

/// <summary>
/// Outcome of a manual review action (confirm / dismiss) on a payment.
/// Modelled as a result rather than an exception so the API layer can map it
/// to a status code without exception-driven control flow on a normal path.
/// </summary>
public enum PaymentReviewResult
{
	/// <summary>The payment moved out of NeedsReview as requested.</summary>
	Applied,

	/// <summary>No payment exists with the requested id.</summary>
	NotFound,

	/// <summary>The payment exists but is not awaiting review.</summary>
	NotAwaitingReview,
}
