using StoCash.Application.Messaging;
using StoCash.Domain.Payments;

namespace StoCash.Application.Reconciliation;

/// <summary>
/// One transfer is told twice when an account is watched by email and read at
/// the bank: seconds later by the email, hours later by the ledger. Without a
/// token the second telling looks like a new transfer, and would settle the
/// next request of the same amount.
/// </summary>
public sealed partial class ReconciliationService
{
	/// <summary>
	/// What a tokenless bank credit means when a payment it may already have
	/// settled exists. Null when it is news, and the candidates are to be
	/// judged as usual: nothing similar was settled, or a waiting request
	/// agrees with the credit (payer's IBAN, name) clearly better.
	///
	/// A payment an email settled is confirmed. One the owner marked by hand
	/// may have been cash, so the waiting requests are flagged, not guessed.
	/// </summary>
	private async Task<ReconciliationResult?> ResolveSameTransferAsync(
		Guid ownerUserId,
		IReadOnlyList<Payment> candidates,
		PaymentNotification notification,
		ConfirmationGate gate,
		CancellationToken cancellationToken
	)
	{
		if (notification.Evidence != SettlementEvidence.Bank)
		{
			return null;
		}

		var settled = await candidateResolver.FindSettledAsync(
			ownerUserId,
			notification,
			cancellationToken
		);
		if (settled.Count == 0)
		{
			return null;
		}

		// Dates are left out: they favour the newest request, which is the
		// waiting one whichever transfer this is.
		var settings = options.Value;
		var prepared = new PreparedNotification(notification with { TransactionDate = null });
		double Score(Payment payment) => CandidateScorer.Score(payment, prepared, settings);

		var likeliest = settled
			.OrderByDescending(Score)
			.ThenByDescending(payment => payment.Evidence == SettlementEvidence.Email)
			.ThenBy(payment => payment.PaidAt)
			.First();
		if (
			candidates.Count > 0
			&& candidates.Max(Score) - Score(likeliest) >= settings.MinimumMargin
		)
		{
			return null;
		}

		return likeliest.Evidence == SettlementEvidence.Email || candidates.Count == 0
			? await TryMatchAsync(likeliest, notification, gate, cancellationToken)
			: await FlagAllAsync(candidates, notification, cancellationToken);
	}
}
