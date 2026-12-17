namespace StoCash.Domain.Payments;

/// <summary>What a webhook tells the integrator happened to a payment.</summary>
public enum PaymentEventType
{
	/// <summary><c>payment.paid</c>: settled, by a notification or by the owner.</summary>
	Paid = 1,

	/// <summary><c>payment.needs_review</c>: left for the owner to confirm.</summary>
	NeedsReview = 2,

	/// <summary><c>payment.expired</c>: nobody paid in time.</summary>
	Expired = 3,
}
