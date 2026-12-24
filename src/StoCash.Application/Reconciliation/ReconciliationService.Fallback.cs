using StoCash.Application.Messaging;
using StoCash.Domain.Payments;

namespace StoCash.Application.Reconciliation;

/// <summary>
/// What happens once the tokenless search has produced candidates. Kept apart
/// from the search so the uniqueness rule — the thing standing between a
/// helpful guess and a wrong confirmation — can be read on its own.
/// </summary>
public sealed partial class ReconciliationService
{
	/// <summary>
	/// A single candidate settles the notification the way it always did. With
	/// several, they are ranked on everything the notification carries, and the
	/// winner has to be both good enough in absolute terms and clearly ahead of
	/// the next one. Failing either, every candidate is flagged for review:
	/// being unable to choose is not a reason to choose anyway.
	/// </summary>
	private async Task<ReconciliationResult> ResolveFallbackAsync(
		IReadOnlyList<Payment> candidates,
		PaymentNotification notification,
		ConfirmationGate gate,
		CancellationToken cancellationToken
	)
	{
		if (candidates.Count == 1)
		{
			return await TryMatchAsync(candidates[0], notification, gate, cancellationToken);
		}

		var settings = options.Value;
		var prepared = new PreparedNotification(notification);
		var best = 0;
		var bestScore = double.NegativeInfinity;
		var runnerUp = double.NegativeInfinity;

		for (var index = 0; index < candidates.Count; index++)
		{
			var score = CandidateScorer.Score(candidates[index], prepared, settings);
			if (score > bestScore)
			{
				runnerUp = bestScore;
				bestScore = score;
				best = index;
			}
			else if (score > runnerUp)
			{
				runnerUp = score;
			}
		}

		if (bestScore >= settings.MinimumScore && bestScore - runnerUp >= settings.MinimumMargin)
		{
			return await TryMatchAsync(candidates[best], notification, gate, cancellationToken);
		}

		return await FlagAllAsync(candidates, notification, cancellationToken);
	}

	private async Task<ReconciliationResult> FlagAllAsync(
		IReadOnlyList<Payment> candidates,
		PaymentNotification notification,
		CancellationToken cancellationToken
	)
	{
		foreach (var candidate in candidates)
		{
			candidate.FlagForReview(notification.ReceivedAt);
		}

		await dbContext.SaveChangesAsync(cancellationToken);
		return new ReconciliationResult(ReconciliationOutcome.Ambiguous, null);
	}
}
