using MimeKit;
using StoCash.Application.Messaging;

namespace StoCash.Email.Parsing;

/// <summary>
/// A parsed MIME message as the pipeline reads it — sender, subject, text, and
/// the text layer of its PDF attachments — for the paths that receive raw MIME
/// (the relay and the Gmail API). The recipient is always supplied by the
/// caller, from something it trusts, never read out of the message.
/// </summary>
public static class MimeEmail
{
	/// <returns>The message, and how many PDF attachments had no text layer.</returns>
	public static async Task<(EmailMessage Message, int UnreadablePdfs)> ReadAsync(
		MimeMessage mime,
		string? deliveredTo,
		CancellationToken cancellationToken
	)
	{
		var (attachments, unreadable) = await PdfAttachmentText.ExtractAsync(
			mime,
			cancellationToken
		);

		var message = new EmailMessage(
			mime.From.Mailboxes.FirstOrDefault()?.Address ?? "unknown",
			mime.Subject,
			mime.TextBody ?? mime.HtmlBody ?? string.Empty,
			mime.Date,
			attachments,
			deliveredTo
		);

		return (message, unreadable);
	}
}
