using MailKit;
using Microsoft.Extensions.Logging;
using MimeKit;
using StoCash.Application.Messaging;
using StoCash.Domain.Notifications;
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
/// Pulling text out of PDF attachments lives in
/// <c>ImapMessageReader.Attachments.cs</c>.
/// </summary>
public sealed partial class ImapMessageReader(ILogger<ImapMessageReader> logger)
{
	public static bool IsRelevant(Envelope? envelope, IReadOnlyList<NotificationSource> sources)
	{
		if (envelope is null)
		{
			return true;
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

	/// <summary>
	/// Which address this message was delivered to, in the order the answer
	/// gets less trustworthy.
	///
	/// <c>Delivered-To</c> first: the receiving MTA prepends it, so on a
	/// forwarded message the topmost one is the address on our own catch-all,
	/// not the customer's own inbox further down the chain. MimeKit's header
	/// indexer returns the first occurrence in document order, which is
	/// exactly that one. <c>X-Original-To</c> is the Postfix-family
	/// equivalent for servers that do not write the first.
	///
	/// The envelope To is last and weakest: on a forward it is whatever the
	/// original message said, so it names the customer's own address rather
	/// than the ingest address. It is kept because a message reaching this
	/// mailbox directly — not forwarded — has nothing else, and null here
	/// means unattributable rather than trusted.
	/// </summary>
	public static string? ResolveRecipient(MimeMessage mime) =>
		ParseAddress(mime.Headers["Delivered-To"])
		?? ParseAddress(mime.Headers["X-Original-To"])
		?? mime.To.Mailboxes.FirstOrDefault()?.Address;

	private static string? ParseAddress(string? headerValue)
	{
		if (string.IsNullOrWhiteSpace(headerValue))
		{
			return null;
		}

		// The header may be a bare address or an angle-addr; both are common,
		// and a value that is neither is not something to attribute on.
		return MailboxAddress.TryParse(headerValue, out var mailbox) ? mailbox.Address : null;
	}
}
