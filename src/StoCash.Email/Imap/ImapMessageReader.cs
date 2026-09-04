using MailKit;
using Microsoft.Extensions.Logging;
using MimeKit;
using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;
using StoCash.Email.Parsing;

namespace StoCash.Email.Imap;

/// <summary>
/// Turns one IMAP message into an <see cref="EmailMessage"/>, including the
/// text layer of any PDF attachment.
///
/// Relevance is decided from the cheap envelope (From/Subject) before the body
/// is downloaded at all: only messages matching a registered
/// NotificationSource's SenderPattern, or carrying the verification marker,
/// are fetched in full. This mirrors the OR condition already enforced
/// upstream by the generated Gmail/Sieve filters, applied again on the StoCash
/// side so unrelated mail reaching this mailbox is skipped before body/PDF
/// parsing.
///
/// Which address a message was delivered to — the thing that decides whose it
/// is — lives in <c>ImapMessageReader.Recipient.cs</c>, and pulling text out of
/// PDF attachments in <c>ImapMessageReader.Attachments.cs</c>.
/// </summary>
public sealed partial class ImapMessageReader(ILogger<ImapMessageReader> logger)
{
	/// <summary>
	/// Scoped the same way the pipeline is: the summary's own recipient picks
	/// the account, and only that account's sources are then asked whether
	/// they recognize the sender. A message on no live ingest address is not
	/// relevant to anyone, so it is never fetched in full.
	///
	/// A null summary is fetched rather than skipped — no envelope means no
	/// grounds to decide, and the pipeline will discard it properly.
	/// </summary>
	public static bool IsRelevant(IMessageSummary? summary, NotificationSourceScope scope)
	{
		if (summary?.Envelope is not { } envelope)
		{
			return true;
		}

		var attribution = scope.Attribute(ResolveRecipient(summary));
		if (!attribution.IsUsable)
		{
			return false;
		}

		var subject = envelope.Subject ?? string.Empty;
		if (subject.Contains(FilterMarker.VerifyMarker, StringComparison.Ordinal))
		{
			return true;
		}

		var from = envelope.From.Mailboxes.FirstOrDefault()?.Address;
		if (string.IsNullOrEmpty(from))
		{
			return false;
		}

		var sources = attribution.Sources;
		for (var index = 0; index < sources.Count; index++)
		{
			if (sources[index].MatchesSender(from))
			{
				return true;
			}
		}

		return false;
	}

	/// <summary>
	/// Returns null when the message could not be fetched, so the caller can
	/// leave the checkpoint where it is and retry on the next poll.
	/// </summary>
	public async Task<EmailMessage?> ReadAsync(
		IMailFolder folder,
		UniqueId uid,
		CancellationToken cancellationToken
	)
	{
		MimeMessage mime;
		try
		{
			mime = await folder.GetMessageAsync(uid, cancellationToken);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogError(
				ex,
				"Failed to fetch IMAP message {Uid}, will retry on the next poll",
				uid
			);
			return null;
		}

		var attachmentTexts = await ExtractPdfTextsAsync(mime, uid, cancellationToken);

		return new EmailMessage(
			mime.From.Mailboxes.FirstOrDefault()?.Address ?? "unknown",
			mime.Subject,
			mime.TextBody ?? mime.HtmlBody ?? string.Empty,
			mime.Date,
			attachmentTexts,
			ResolveRecipient(mime)
		);
	}
}
