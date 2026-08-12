using StoCash.Application.Messaging;
using StoCash.Domain.Payments;

namespace StoCash.Application.Reconciliation;

/// <summary>
/// What happens once a tokenless tier has produced candidates. Kept apart from
/// the tier order so the uniqueness rule — the thing standing between a
/// helpful guess and a wrong confirmation — can be read on its own.
/// </summary>
public sealed partial class ReconciliationService
{
	/// <summary>
	/// A fallback signal may only auto-confirm when it is unambiguous;
	/// otherwise every candidate is flagged for manual review.
	/// </summary>
	private async Task<ReconciliationResult> ResolveFallbackAsync(
		IReadOnlyList<Payment> candidates,
		PaymentNotification notification,
		CancellationToken cancellationToken
	)
	{
		if (candidates.Count == 1)
		{
			return await TryMatchAsync(candidates[0], notification, cancellationToken);
		}

		var now = timeProvider.GetUtcNow();
		foreach (var candidate in candidates)
		{
			candidate.FlagForReview(now);
		}

		await dbContext.SaveChangesAsync(cancellationToken);
		return new ReconciliationResult(ReconciliationOutcome.Ambiguous, null);
	}
}
