using Microsoft.Extensions.Logging;
using StoCash.Application.Abstractions;
using StoCash.Application.Mailboxes;
using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;
using StoCash.Application.Reconciliation;
using StoCash.Domain.Mailboxes;

namespace StoCash.Email.Ingestion;

/// <summary>
/// What happens to one ingested message, independent of how it arrived.
///
/// The order is the security rule. Attribution comes first, from the address
/// the message was delivered to: a message nobody's ingest address received is
/// discarded before anything reads its contents. Only then is it matched
/// against that account's own sources by its <c>From</c> header, which is a
/// check and never an identifier.
///
/// Returning a result rather than only logging is what lets the development
/// simulation endpoint run this exact code instead of its own copy of these
/// rules — the copy is how the two would drift.
/// </summary>
public sealed class EmailIngestionPipeline(
	IEmailParser parser,
	ReconciliationService reconciliationService,
	NotificationSourceVerificationService verificationService,
	ForwardingConfirmationService forwardingConfirmations,
	NotificationSourceResolver sourceResolver,
	MailboxInbox inbox,
	ILogger<EmailIngestionPipeline> logger
)
{
	public async Task<MessageIngestionResult> ProcessAsync(
		EmailMessage message,
		NotificationSourceScope scope,
		CancellationToken cancellationToken = default
	)
	{
		var attribution = scope.Attribute(message.DeliveredTo);

		if (!attribution.IsUsable)
		{
			logger.LogWarning(
				"Discarded a message delivered to {DeliveredTo}: it is not a live ingest "
					+ "address, so there is no account it could belong to",
				message.DeliveredTo ?? "(no recipient)"
			);
			return MessageIngestionResult.Unattributable;
		}

		// Google talking about the mailbox, before anything treats the message
		// as a bank talking about money.
		if (
			await forwardingConfirmations.TryHandleAsync(
				message,
				attribution.ConnectedMailboxId,
				cancellationToken
			)
		)
		{
			await inbox.RecordAsync(
				message,
				attribution,
				InboxEntryKind.ProviderMessage,
				null,
				cancellationToken: cancellationToken
			);
			return MessageIngestionResult.ForwardingConfirmation;
		}

		if (
			await verificationService.TryHandleAsync(
				message,
				attribution.OwnerUserId,
				cancellationToken
			)
		)
		{
			await inbox.RecordAsync(
				message,
				attribution,
				InboxEntryKind.VerificationProbe,
				null,
				cancellationToken: cancellationToken
			);
			return MessageIngestionResult.VerificationProbe;
		}

		var matched = NotificationSourceResolver.Match(attribution.Sources, message.From);
		var match = await sourceResolver.WithTemplatesAsync(matched, cancellationToken);

		// Readable or not, the bank's own mail proves the filter's sender half.
		if (match.Source is { } source)
		{
			await verificationService.RecordArrivalAsync(source.Id, cancellationToken);
		}

		var notification = parser.Parse(message, match.Source, match.Templates);
		if (notification is null)
		{
			logger.LogWarning(
				"Could not extract a payment notification from a message received at {ReceivedAt}",
				message.ReceivedAt
			);
			await inbox.RecordAsync(
				message,
				attribution,
				InboxEntryKind.Unreadable,
				null,
				match.Source?.Id,
				cancellationToken
			);
			return MessageIngestionResult.NotParseable;
		}

		// In Cloud mode the owner is the mailbox's, not the matched source's:
		// the envelope is what attributes, and a source only says which bank.
		// SelfHosted has no envelope hop, so it falls back to the source.
		var owner = attribution.OwnerUserId ?? match.Source?.OwnerUserId;

		var result = await reconciliationService.ReconcileAsync(
			notification,
			owner,
			cancellationToken
		);

		// The kind and the confidence are logged because they are what decided
		// the outcome for a tokenless message, and an operator asking "why was
		// this only flagged?" has nothing else to look at.
		logger.LogInformation(
			"Reconciled a {Kind} notification (token {Token}, confidence {Confidence:F2}): "
				+ "{Outcome}",
			notification.Kind,
			notification.Token,
			notification.Confidence.Overall,
			result.Outcome
		);

		await inbox.RecordAsync(
			message,
			attribution,
			InboxEntryKind.Notification,
			result,
			match.Source?.Id,
			cancellationToken
		);
		return MessageIngestionResult.Reconciled(result);
	}
}
