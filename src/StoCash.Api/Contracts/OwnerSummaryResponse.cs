using StoCash.Application.Summary;

namespace StoCash.Api.Contracts;

/// <param name="PaymentsByStatus">Every status, keyed by name, zero where the owner has none.</param>
/// <param name="NeedingReview">The payments waiting for the owner to confirm or dismiss them.</param>
public sealed record OwnerSummaryResponse(
	int Payments,
	IReadOnlyDictionary<string, int> PaymentsByStatus,
	int NeedingReview,
	int PayoutAccounts,
	int ConnectedMailboxes
)
{
	public static OwnerSummaryResponse FromDomain(OwnerSummary summary) =>
		new(
			summary.Payments,
			summary.PaymentsByStatus.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value),
			summary.NeedingReview,
			summary.PayoutAccounts,
			summary.ConnectedMailboxes
		);
}
