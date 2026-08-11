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
/// </summary>
public sealed class ImapMessageReader(ILogger<ImapMessageReader> logger)
{
	private const string PdfMimeType = "application/pdf";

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
			attachmentTexts
		);
	}

	private async Task<IReadOnlyList<string>> ExtractPdfTextsAsync(
		MimeMessage mime,
		UniqueId uid,
		CancellationToken cancellationToken
	)
	{
		List<string>? texts = null;

		foreach (var part in mime.BodyParts.OfType<MimePart>())
		{
			if (!part.ContentType.MimeType.Equals(PdfMimeType, StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}

			if (part.Content is null)
			{
				continue;
			}

			using var memory = new MemoryStream();
			await part.Content.DecodeToAsync(memory, cancellationToken);

			var text = PdfTextExtractor.TryExtractText(memory.ToArray());
			if (string.IsNullOrWhiteSpace(text))
			{
				logger.LogWarning(
					"Could not extract text from a PDF attachment on message {Uid}",
					uid
				);
				continue;
			}

			texts ??= [];
			texts.Add(text);
		}

		return texts ?? (IReadOnlyList<string>)[];
	}
}
