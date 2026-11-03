using MimeKit;

namespace StoCash.Email.Parsing;

/// <summary>
/// The text layer of every PDF attachment on a message, whichever way the
/// message arrived — polled over IMAP or pushed by the relay.
///
/// Many Italian bank notifications never echo the causale in the body and only
/// attach a contabile that does, so this is often where the token actually
/// comes from. Text layer only — no OCR — so extraction stays deterministic.
/// </summary>
public static class PdfAttachmentText
{
	private const string PdfMimeType = "application/pdf";

	/// <returns>
	/// The texts found, and how many PDFs had none — reported rather than
	/// logged here, so each caller can say which message it was.
	/// </returns>
	public static async Task<(IReadOnlyList<string> Texts, int Unreadable)> ExtractAsync(
		MimeMessage mime,
		CancellationToken cancellationToken
	)
	{
		List<string>? texts = null;
		var unreadable = 0;

		foreach (var part in mime.BodyParts.OfType<MimePart>())
		{
			if (
				part.Content is null
				|| !part.ContentType.MimeType.Equals(
					PdfMimeType,
					StringComparison.OrdinalIgnoreCase
				)
			)
			{
				continue;
			}

			using var memory = new MemoryStream();
			await part.Content.DecodeToAsync(memory, cancellationToken);

			var text = PdfTextExtractor.TryExtractText(
				memory.GetBuffer().AsMemory(0, (int)memory.Length)
			);
			if (string.IsNullOrWhiteSpace(text))
			{
				unreadable++;
				continue;
			}

			texts ??= [];
			texts.Add(text);
		}

		return (texts ?? (IReadOnlyList<string>)[], unreadable);
	}
}
