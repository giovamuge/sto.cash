using System.Runtime.InteropServices;
using UglyToad.PdfPig;

namespace StoCash.Email.Parsing;

/// <summary>
/// Extracts the text layer from a PDF attachment (e.g. a bank transfer
/// receipt/"contabile") using PdfPig. Text-layer extraction only, no OCR —
/// stays deterministic, and only works for PDFs with a real text layer (the
/// normal case for bank-generated receipts, not scanned images).
///
/// A contabile is one or two pages. The attachment is chosen by the sender,
/// so the work is bounded: past <see cref="MaxBytes"/> it is not opened, and
/// only the first <see cref="MaxPages"/> pages are read.
/// </summary>
public static class PdfTextExtractor
{
	public const int MaxBytes = 5 * 1024 * 1024;
	public const int MaxPages = 5;

	public static string? TryExtractText(ReadOnlyMemory<byte> pdfBytes)
	{
		if (pdfBytes.Length > MaxBytes)
		{
			return null;
		}

		try
		{
			// Read in place: the decoded attachment is already in memory.
			using var stream = MemoryMarshal.TryGetArray(pdfBytes, out var segment)
				? new MemoryStream(segment.Array!, segment.Offset, segment.Count, writable: false)
				: new MemoryStream(pdfBytes.ToArray(), writable: false);
			using var document = PdfDocument.Open(stream);
			var pages = new List<string>(Math.Min(document.NumberOfPages, MaxPages));
			for (var number = 1; number <= document.NumberOfPages && number <= MaxPages; number++)
			{
				pages.Add(document.GetPage(number).Text);
			}

			return string.Join('\n', pages);
		}
		catch (Exception)
		{
			return null;
		}
	}
}
