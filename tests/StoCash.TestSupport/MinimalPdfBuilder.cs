using System.Text;

namespace StoCash.TestSupport;

/// <summary>
/// Hand-builds a minimal, byte-accurate single-page PDF containing the given
/// text, so tests can exercise PdfTextExtractor without a PDF-writing
/// dependency. ASCII text only — offsets are computed as char lengths, which
/// only match byte lengths for single-byte content.
/// </summary>
public static class MinimalPdfBuilder
{
	public static byte[] Create(string text)
	{
		var content = $"BT /F1 12 Tf 10 100 Td ({Escape(text)}) Tj ET";

		var objects = new[]
		{
			"1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n",
			"2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n",
			"3 0 obj\n<< /Type /Page /Parent 2 0 R "
				+ "/Resources << /Font << /F1 4 0 R >> >> "
				+ "/MediaBox [0 0 400 200] /Contents 5 0 R >>\nendobj\n",
			"4 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n",
			$"5 0 obj\n<< /Length {content.Length} >>\nstream\n{content}\nendstream\nendobj\n",
		};

		var body = new StringBuilder("%PDF-1.4\n");
		var offsets = new int[objects.Length];

		for (var i = 0; i < objects.Length; i++)
		{
			offsets[i] = body.Length;
			body.Append(objects[i]);
		}

		var xrefOffset = body.Length;
		body.Append($"xref\n0 {objects.Length + 1}\n");
		body.Append("0000000000 65535 f \n");
		foreach (var offset in offsets)
		{
			body.Append($"{offset:D10} 00000 n \n");
		}

		body.Append(
			$"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF"
		);

		return Encoding.ASCII.GetBytes(body.ToString());
	}

	private static string Escape(string text) =>
		text.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
}
