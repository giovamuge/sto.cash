using StoCash.Domain.Payments;
using StoCash.Domain.Webhooks;

namespace StoCash.Api.Contracts;

/// <param name="Outcome">
/// What happens to the test payment: <c>payment.paid</c>,
/// <c>payment.needs_review</c> or <c>payment.expired</c> — the event its
/// webhook then receives.
/// </param>
public sealed record SimulatePaymentRequest(string Outcome)
{
	public PaymentEventType? ToEventType() =>
		Outcome switch
		{
			PaymentEventNames.Paid => PaymentEventType.Paid,
			PaymentEventNames.NeedsReview => PaymentEventType.NeedsReview,
			PaymentEventNames.Expired => PaymentEventType.Expired,
			_ => null,
		};
}
