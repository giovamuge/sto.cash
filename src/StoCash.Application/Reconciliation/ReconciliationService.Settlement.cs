using StoCash.Application.Messaging;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Reconciliation;

/// <summary>
/// What happens to a payment once one has been chosen — by token or by
/// ranking, it makes no difference here. Split from the choosing so the two
/// questions stay separately readable: <em>which payment</em> is an
/// attribution and matching problem, <em>what to do to it</em> is a state
/// transition plus the one side effect the integrator hears about.
///
/// The worker, a relay retry and the owner can reach the same payment at
/// once. Each transition is saved against the version it read and, when
/// another writer got there first, judged again against what that writer
/// left: a payment settled meanwhile reports AlreadyPaid, and the integrator
/// hears about it once.
/// </summary>
public sealed partial class ReconciliationService
{
	private static ConfirmationGate Soften(ConfirmationGate gate) =>
		gate == ConfirmationGate.Ignore ? ConfirmationGate.Review : gate;

	private async Task<ReconciliationResult> TryMatchAsync(
		Payment payment,
		PaymentNotification notification,
		ConfirmationGate gate,
		CancellationToken cancellationToken
	)
	{
		var now = timeProvider.GetUtcNow();
		if (
			gate == ConfirmationGate.Review
			&& await dbContext.SaveResolvingConflictsAsync(
				payment,
				() => payment.FlagForReview(now),
				cancellationToken
			)
		)
		{
			return new ReconciliationResult(ReconciliationOutcome.ReviewRequired, payment.Id);
		}

		var matchResult = await dbContext.SaveResolvingConflictsAsync(
			payment,
			() =>
				payment.TryMarkPaid(
					notification.Amount,
					notification.Currency,
					notification.ReceivedAt,
					now
				),
			cancellationToken
		);

		// Only a fresh transition is worth announcing: replaying the same
		// notification reports AlreadyPaid and must not call the integrator
		// again, or an idempotent ingestion would produce duplicate callbacks.
		if (matchResult == PaymentMatchResult.Matched)
		{
			await NotifyCallbackAsync(payment, cancellationToken);
		}

		return new ReconciliationResult(MapOutcome(matchResult), payment.Id);
	}

	private static ReconciliationOutcome MapOutcome(PaymentMatchResult matchResult) =>
		matchResult switch
		{
			PaymentMatchResult.Matched => ReconciliationOutcome.Matched,
			PaymentMatchResult.AlreadyPaid => ReconciliationOutcome.AlreadyPaid,
			PaymentMatchResult.AmountMismatch => ReconciliationOutcome.AmountMismatch,
			PaymentMatchResult.CurrencyMismatch => ReconciliationOutcome.CurrencyMismatch,
			PaymentMatchResult.Expired => ReconciliationOutcome.Expired,
			PaymentMatchResult.NotPending => ReconciliationOutcome.NotPending,
			_ => throw new ArgumentOutOfRangeException(nameof(matchResult), matchResult, null),
		};
}
