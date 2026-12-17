using StoCash.Domain.Payments;

namespace StoCash.Domain.Webhooks;

/// <summary>The event names an integrator switches on: part of the public contract.</summary>
public static class PaymentEventNames
{
	public const string Paid = "payment.paid";
	public const string NeedsReview = "payment.needs_review";
	public const string Expired = "payment.expired";

	public static string Of(PaymentEventType type) =>
		type switch
		{
			PaymentEventType.Paid => Paid,
			PaymentEventType.NeedsReview => NeedsReview,
			PaymentEventType.Expired => Expired,
			_ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
		};
}
