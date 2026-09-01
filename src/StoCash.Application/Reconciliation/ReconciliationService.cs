using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Application.Messaging;
using StoCash.Application.Webhooks;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Reconciliation;

/// <summary>
/// Matches a parsed payment notification against a pending payment and, on
/// success, transitions it from Pending to Paid. This is an indirect signal,
/// not direct confirmation from the payment provider. Processing the same
/// notification more than once is idempotent: it never creates duplicate
/// payments or corrupts state.
///
/// The token is the primary match: an exact lookup, unconditional. When a
/// notification carries no token (some providers never echo the causale), the
/// pending payments that could explain it are ranked on everything else it
/// carries — amount, currency, IBAN, counterparty, date, a degraded reference
/// — and the winner settles it only if it is clearly ahead. Otherwise every
/// candidate is flagged NeedsReview rather than guessed.
///
/// Running across all of that is the interpretation gate: what the message
/// says it is. An amount that matches perfectly still cannot settle a payment
/// when the sentence around it says the transfer was rejected.
/// </summary>
public sealed partial class ReconciliationService(
	StoCashDbContext dbContext,
	PaymentCandidateResolver candidateResolver,
	PaymentCallbackNotifier callbackNotifier,
	TimeProvider timeProvider,
	IOptions<ReconciliationOptions> options
)
{
	/// <summary>
	/// <paramref name="ownerUserId"/> is the account the message was
	/// attributed to, normally from the notification source whose sender
	/// pattern matched. The token path ignores it — a token is globally unique
	/// and is itself the proof of which payment is meant. The tokenless path
	/// requires it, and refuses to run without it.
	/// </summary>
	public async Task<ReconciliationResult> ReconcileAsync(
		PaymentNotification notification,
		Guid? ownerUserId,
		CancellationToken cancellationToken = default
	)
	{
		var gate = TransactionGate.Evaluate(notification, options.Value);

		if (notification.Token is not null)
		{
			var payment = await candidateResolver.FindByTokenAsync(
				notification.Token,
				cancellationToken
			);

			// A message naming a specific payment is never dropped: the most a
			// kind classification may do to a token match is ask a human.
			return payment is null
				? new ReconciliationResult(ReconciliationOutcome.TokenNotFound, null)
				: await TryMatchAsync(payment, notification, Soften(gate), cancellationToken);
		}

		if (gate == ConfirmationGate.Ignore)
		{
			return new ReconciliationResult(ReconciliationOutcome.NotATransaction, null);
		}

		// No token and no owner: there is nothing that says whose payment this
		// could be, and guessing across accounts is precisely the failure this
		// guards against.
		if (ownerUserId is not { } owner)
		{
			return new ReconciliationResult(ReconciliationOutcome.SenderNotAttributable, null);
		}

		var candidates = await candidateResolver.FindCandidatesAsync(
			owner,
			notification,
			cancellationToken
		);

		return candidates.Count == 0
			? new ReconciliationResult(ReconciliationOutcome.NoCandidateFound, null)
			: await ResolveFallbackAsync(candidates, notification, gate, cancellationToken);
	}

	private static ConfirmationGate Soften(ConfirmationGate gate) =>
		gate == ConfirmationGate.Ignore ? ConfirmationGate.Review : gate;

	private async Task<ReconciliationResult> TryMatchAsync(
		Payment payment,
		PaymentNotification notification,
		ConfirmationGate gate,
		CancellationToken cancellationToken
	)
	{
		if (gate == ConfirmationGate.Review && payment.FlagForReview(timeProvider.GetUtcNow()))
		{
			await dbContext.SaveChangesAsync(cancellationToken);
			return new ReconciliationResult(ReconciliationOutcome.ReviewRequired, payment.Id);
		}

		var matchResult = payment.TryMarkPaid(
			notification.Amount,
			notification.Currency,
			notification.ReceivedAt,
			timeProvider.GetUtcNow()
		);

		await dbContext.SaveChangesAsync(cancellationToken);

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
