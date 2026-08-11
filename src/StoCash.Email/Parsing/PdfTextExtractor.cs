using UglyToad.PdfPig;

namespace StoCash.Email.Parsing;

/// <summary>
/// Extracts the text layer from a PDF attachment (e.g. a bank transfer
/// receipt/"contabile") using PdfPig. Text-layer extraction only, no OCR —
/// stays deterministic, and only works for PDFs with a real text layer (the
/// normal case for bank-generated receipts, not scanned images).
/// </summary>
public static class PdfTextExtractor
{
	public static string? TryExtractText(byte[] pdfBytes)
	{
		try
		{
			using var document = PdfDocument.Open(pdfBytes);
			return string.Join('\n', document.GetPages().Select(page => page.Text));
		}
		catch (Exception)
		{
			return null;
		}
	}
}
