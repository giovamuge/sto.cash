using Microsoft.Extensions.Logging;
using MimeKit;
using StoCash.Application.Mailboxes;
using StoCash.Application.NotificationSources;
using StoCash.Application.Reconciliation;
using StoCash.Application.Webhooks;
using StoCash.Email.Ingestion;
using StoCash.Email.Parsing;

namespace StoCash.Email.Inbound;

/// <summary>
/// One message pushed by the inbound relay: the raw MIME, and the envelope
/// recipient the relay's MX accepted it for.
///
/// This is the path the redesign asked for (docs/REDESIGN.md §2.4): the
/// recipient is the SMTP envelope's, handed over signed, rather than read back
/// out of <c>Delivered-To</c>/<c>X-Original-To</c> headers that anyone able to
/// mail the ingestion inbox directly could have written themselves. The
/// message's own headers are never consulted for attribution here.
///
/// Attribution runs before the message is parsed: mail for an address nobody
/// holds — the catch-all's dictionary traffic — costs one indexed lookup and
/// no MIME or PDF work. PDFs are read only when one of that mailbox's banks
/// sent the message, as the IMAP poller downloads only those in full: anyone
/// who knows an address can send to it. After that it is the same
/// <see cref="EmailIngestionPipeline"/> the IMAP poller runs.
/// </summary>
public sealed class RelayedEmailReceiver(
	NotificationSourceResolver sourceResolver,
	EmailIngestionPipeline pipeline,
	MailboxInbox inbox,
	PaymentCallbackDelivery callbacks,
	ILogger<RelayedEmailReceiver> logger
)
{
	public async Task<MessageIngestionResult> ReceiveAsync(
		Stream rawMime,
		string envelopeRecipient,
		CancellationToken cancellationToken
	)
	{
		var scope = await sourceResolver.LoadScopeForAsync(envelopeRecipient, cancellationToken);
		var attribution = scope.Attribute(envelopeRecipient);
		if (!attribution.IsUsable)
		{
			logger.LogInformation(
				"Discarded a relayed message for {Recipient}: not a live ingest address",
				envelopeRecipient
			);
			return MessageIngestionResult.Unattributable;
		}

		// Persistent: the entities read from the buffer in place instead of
		// each copying its slice. The buffer outlives this call (the endpoint
		// disposes it), and the message is read out before then.
		var mime = await MimeMessage.LoadAsync(rawMime, persistent: true, cancellationToken);
		var (message, unreadable) = await MimeEmail.ReadAsync(
			mime,
			envelopeRecipient,
			cancellationToken,
			withAttachments: attribution.IsFromSource(mime.From.Mailboxes.FirstOrDefault()?.Address)
		);
		if (unreadable > 0)
		{
			logger.LogWarning(
				"Could not extract text from {Count} PDF attachment(s) on a relayed message",
				unreadable
			);
		}

		var result = await pipeline.ProcessAsync(message, scope, cancellationToken);

		// A pushed message is a run of its own: there is no worker whose run
		// could purge the inbox for it.
		await inbox.PurgeExpiredAsync(cancellationToken);

		// Just the payment this message settled; a callback that fails here is
		// tried again by the next worker run.
		if (result.Reconciliation is { Outcome: ReconciliationOutcome.Matched, PaymentId: { } id })
		{
			await callbacks.DeliverAsync(id, cancellationToken);
		}

		return result;
	}
}
