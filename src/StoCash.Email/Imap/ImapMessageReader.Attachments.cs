using MailKit;
using Microsoft.Extensions.Logging;
using MimeKit;
using StoCash.Email.Parsing;

namespace StoCash.Email.Imap;

/// <summary>
/// The text layer of any PDF attachment on a message — see
/// <see cref="PdfAttachmentText"/>, shared with the relay path — logged
/// against the IMAP uid it came from.
/// </summary>
public sealed partial class ImapMessageReader
{
	private async Task<IReadOnlyList<string>> ExtractPdfTextsAsync(
		MimeMessage mime,
		UniqueId uid,
		CancellationToken cancellationToken
	)
	{
		var (texts, unreadable) = await PdfAttachmentText.ExtractAsync(mime, cancellationToken);
		if (unreadable > 0)
		{
			logger.LogWarning(
				"Could not extract text from {Count} PDF attachment(s) on message {Uid}",
				unreadable,
				uid
			);
		}

		return texts;
	}
}
