using MailKit;
using Microsoft.Extensions.Logging;
using MimeKit;
using StoCash.Email.Parsing;

namespace StoCash.Email.Imap;

/// <summary>
/// The text layer of any PDF attachment on a message.
///
/// Split from reading the message because it is a different job on different
/// input: many Italian bank notifications never echo the causale in the body
/// and only attach a contabile that does, so this is where the token often
/// actually comes from. Text layer only — no OCR — so extraction stays
/// deterministic.
/// </summary>
public sealed partial class ImapMessageReader
{
	private const string PdfMimeType = "application/pdf";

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
