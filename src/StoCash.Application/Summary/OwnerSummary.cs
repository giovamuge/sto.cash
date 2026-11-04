using StoCash.Domain.Payments;

namespace StoCash.Application.Summary;

/// <summary>
/// The counts a client shows beside its navigation. Every status is present,
/// zero when the owner has none, so a client never has to tell "none" from
/// "not reported".
/// </summary>
public sealed record OwnerSummary(
	IReadOnlyDictionary<PaymentStatus, int> PaymentsByStatus,
	int PayoutAccounts,
	int ConnectedMailboxes
)
{
	public int Payments => PaymentsByStatus.Values.Sum();

	/// <summary>Payments waiting for the owner to confirm or dismiss them.</summary>
	public int NeedingReview => PaymentsByStatus[PaymentStatus.NeedsReview];
}
