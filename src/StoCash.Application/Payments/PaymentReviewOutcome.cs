using StoCash.Domain.Payments;

namespace StoCash.Application.Payments;

/// <summary>
/// Result of a manual review action, carrying both what happened and the
/// payment it happened to. A struct: the outcome is returned on every call
/// and never needs to live on the heap.
/// </summary>
public readonly record struct PaymentReviewOutcome(PaymentReviewResult Result, Payment? Payment)
{
	public static PaymentReviewOutcome NotFound() => new(PaymentReviewResult.NotFound, null);

	public static PaymentReviewOutcome NotAwaitingReview(Payment payment) =>
		new(PaymentReviewResult.NotAwaitingReview, payment);

	public static PaymentReviewOutcome Applied(Payment payment) =>
		new(PaymentReviewResult.Applied, payment);
}
