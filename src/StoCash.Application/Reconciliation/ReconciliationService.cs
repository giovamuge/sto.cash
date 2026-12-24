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
/// The token is the fast path: an exact lookup of which payment is meant. It
/// is not proof that a payment happened, and it is not a secret — it goes in
/// the transfer reference and is handed to the payer by design — so in Cloud
/// mode the payment it names must still belong to the account the message was
/// delivered to. When a notification carries no token (some providers never
/// echo the causale), the pending payments that could explain it are ranked on
/// everything else it carries — amount, currency, IBAN, counterparty, date, a
/// degraded reference — and the winner settles it only if it is clearly ahead.
/// Otherwise every candidate is flagged NeedsReview rather than guessed.
///
/// Running across all of that is the interpretation gate: what the message
/// says it is. An amount that matches perfectly still cannot settle a payment
/// when the sentence around it says the transfer was rejected.
///
/// This file is which payment a notification may act on. What then happens to
/// it is <c>ReconciliationService.Settlement.cs</c>.
/// </summary>
public sealed partial class ReconciliationService(
	StoCashDbContext dbContext,
	PaymentCandidateResolver candidateResolver,
	IOptions<ReconciliationOptions> options,
	IOptions<DeploymentOptions> deploymentOptions
)
{
	/// <summary>
	/// <paramref name="ownerUserId"/> is the account the message was
	/// attributed to. In Cloud mode that comes from the ingest address it was
	/// delivered to, and every path checks it — the token path included,
	/// because the token proves which payment is meant, not that the person
	/// sending the message is entitled to settle it.
	///
	/// In SelfHosted mode the operator owns the ingestion mailbox, so a
	/// message in it is theirs by definition and the token path needs no
	/// separate owner. The tokenless path still requires one either way: an
	/// amount is a shape many accounts' payments share.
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

			if (payment is null)
			{
				return new ReconciliationResult(ReconciliationOutcome.TokenNotFound, null);
			}

			if (!MayActOn(payment, ownerUserId))
			{
				return new ReconciliationResult(ReconciliationOutcome.TokenOwnerMismatch, null);
			}

			// A message naming a specific payment is never dropped: the most a
			// kind classification may do to a token match is ask a human.
			return await TryMatchAsync(payment, notification, Soften(gate), cancellationToken);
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

		if (
			await ResolveSameTransferAsync(
				owner,
				candidates,
				notification,
				gate,
				cancellationToken
			) is
			{ } alreadyCounted
		)
		{
			return alreadyCounted;
		}

		return candidates.Count == 0
			? new ReconciliationResult(ReconciliationOutcome.NoCandidateFound, null)
			: await ResolveFallbackAsync(candidates, notification, gate, cancellationToken);
	}

	/// <summary>
	/// Whether the account this message was attributed to is allowed to settle
	/// this payment. SelfHosted has no separate attribution to check: the
	/// operator's own IMAP credentials already establish that everything in
	/// the mailbox is theirs.
	/// </summary>
	private bool MayActOn(Payment payment, Guid? ownerUserId)
	{
		if (deploymentOptions.Value.Mode == DeploymentMode.SelfHosted)
		{
			return true;
		}

		return ownerUserId == payment.OwnerUserId;
	}
}
