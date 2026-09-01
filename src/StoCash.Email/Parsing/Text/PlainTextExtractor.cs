using System.Net;
using System.Text.RegularExpressions;

namespace StoCash.Email.Parsing.Text;

/// <summary>
/// Flattens an HTML notification into the plain text everything downstream
/// reads. Bank notifications are frequently HTML-only, and a parser looking
/// for "Importo:" in raw markup finds it wrapped in three spans and a table
/// cell.
///
/// Block-level tags become newlines rather than disappearing: the line a
/// number sits on is what bounds its context window, so collapsing a table
/// into one long line would let a balance in the next row qualify the
/// transaction amount in this one.
/// </summary>
public static partial class PlainTextExtractor
{
	public static string ToPlainText(string text)
	{
		if (string.IsNullOrEmpty(text) || !HtmlHintRegex().IsMatch(text))
		{
			return text;
		}

		var stripped = InvisibleRegex().Replace(text, " ");
		stripped = CellRegex().Replace(stripped, " ");
		stripped = BlockRegex().Replace(stripped, "\n");
		stripped = TagRegex().Replace(stripped, " ");

		var decoded = WebUtility.HtmlDecode(stripped);
		decoded = HorizontalSpaceRegex().Replace(decoded, " ");

		return BlankLineRegex().Replace(decoded, "\n").Trim();
	}

	[GeneratedRegex(@"<\s*/?\s*(?:html|body|br|p|div|table|tr|td|th|span|a|ul|li|h[1-6])\b")]
	private static partial Regex HtmlHintRegex();

	[GeneratedRegex(
		@"<\s*(script|style|head)\b[^>]*>.*?<\s*/\s*\1\s*>",
		RegexOptions.IgnoreCase | RegexOptions.Singleline
	)]
	private static partial Regex InvisibleRegex();

	[GeneratedRegex(@"<\s*/\s*(?:td|th)\s*>", RegexOptions.IgnoreCase)]
	private static partial Regex CellRegex();

	[GeneratedRegex(
		@"<\s*(?:br\s*/?|/\s*(?:p|div|tr|li|h[1-6]|table|ul|ol))\s*>",
		RegexOptions.IgnoreCase
	)]
	private static partial Regex BlockRegex();

	[GeneratedRegex(@"<[^>]*>")]
	private static partial Regex TagRegex();

	[GeneratedRegex(@"[^\S\n]+")]
	private static partial Regex HorizontalSpaceRegex();

	[GeneratedRegex(@"\s*\n\s*\n\s*")]
	private static partial Regex BlankLineRegex();
}
