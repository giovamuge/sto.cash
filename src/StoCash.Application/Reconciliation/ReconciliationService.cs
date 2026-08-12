using StoCash.Application.Messaging;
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
/// notification carries no token (some providers never echo the causale), two
/// fallback tiers are tried instead, in order: an IBAN match, then a
/// uniqueness-gated amount+currency+time-window match. Either tier
/// auto-confirms only when it finds exactly one pending candidate; more than
/// one flags every candidate NeedsReview rather than guessing.
/// </summary>
public sealed class ReconciliationService(
	StoCashDbContext dbContext,
	PaymentCandidateResolver candidateResolver,
	TimeProvider timeProvider
)
{
	/// <summary>
	/// <paramref name="ownerUserId"/> is the account the message was
	/// attributed to, normally from the notification source whose sender
	/// pattern matched. The token path ignores it — a token is globally unique
	/// and is itself the proof of which payment is meant. The fallback tiers
	/// require it, and refuse to run without it.
	/// </summary>
	public async Task<ReconciliationResult> ReconcileAsync(
		PaymentNotification notification,
		Guid? ownerUserId,
		CancellationToken cancellationToken = default
	)
	{
		if (notification.Token is not null)
		{
			var payment = await candidateResolver.FindByTokenAsync(
				notification.Token,
				cancellationToken
			);

			return payment is null
				? new ReconciliationResult(ReconciliationOutcome.TokenNotFound, null)
				: await TryMatchAsync(payment, notification, cancellationToken);
		}

		// No token and no owner: there is nothing that says whose payment this
		// could be, and guessing across accounts is precisely the failure this
		// guards against.
		if (ownerUserId is not { } owner)
		{
			return new ReconciliationResult(ReconciliationOutcome.SenderNotAttributable, null);
		}

		if (notification.Iban is not null)
		{
			var candidates = await candidateResolver.FindByIbanAsync(
				owner,
				notification.Iban,
				cancellationToken
			);

			if (candidates.Count > 0)
			{
				return await ResolveFallbackAsync(candidates, notification, cancellationToken);
			}
		}

		if (notification.Amount is not null && notification.Currency is not null)
		{
			var candidates = await candidateResolver.FindByAmountAsync(
				owner,
				notification.Amount.Value,
				notification.Currency,
				notification.ReceivedAt,
				cancellationToken
			);

			return candidates.Count == 0
				? new ReconciliationResult(ReconciliationOutcome.NoCandidateFound, null)
				: await ResolveFallbackAsync(candidates, notification, cancellationToken);
		}

		return new ReconciliationResult(ReconciliationOutcome.NoCandidateFound, null);
	}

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

	private async Task<ReconciliationResult> TryMatchAsync(
		Payment payment,
		PaymentNotification notification,
		CancellationToken cancellationToken
	)
	{
		var matchResult = payment.TryMarkPaid(
			notification.Amount,
			notification.Currency,
			notification.ReceivedAt,
			timeProvider.GetUtcNow()
		);

		await dbContext.SaveChangesAsync(cancellationToken);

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
