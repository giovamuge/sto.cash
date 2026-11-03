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
///
/// The markup is chosen by whoever sent the message, so every pass is linear
/// in its length: no pattern here may rescan the rest of the text from each
/// position it fails at (an unclosed <c>&lt;style&gt;</c> repeated ten
/// thousand times made the old invisible-element pattern quadratic).
/// </summary>
public static partial class PlainTextExtractor
{
	private static readonly string[] InvisibleElements = ["script", "style", "head"];

	public static string ToPlainText(string text)
	{
		if (string.IsNullOrEmpty(text) || !HtmlHintRegex().IsMatch(text))
		{
			return text;
		}

		var stripped = RemoveInvisible(text);
		stripped = CellRegex().Replace(stripped, " ");
		stripped = BlockRegex().Replace(stripped, "\n");
		stripped = TagRegex().Replace(stripped, " ");

		var decoded = WebUtility.HtmlDecode(stripped);
		decoded = HorizontalSpaceRegex().Replace(decoded, " ");

		return BlankLineRegex().Replace(decoded, "\n").Trim();
	}

	[GeneratedRegex(@"<\s*/?\s*(?:html|body|br|p|div|table|tr|td|th|span|a|ul|li|h[1-6])\b")]
	private static partial Regex HtmlHintRegex();

	/// <summary>
	/// Drops each script, style and head element with its content. An element
	/// whose closing tag never comes is left to the tag pass, as the old
	/// pattern did — and once a closing tag is known to be absent it is never
	/// searched for again, which is what keeps the whole pass linear.
	/// </summary>
	private static string RemoveInvisible(string text)
	{
		System.Text.StringBuilder? result = null;
		var unclosed = new bool[InvisibleElements.Length];
		var copiedUpTo = 0;
		var position = 0;

		while ((position = text.IndexOf('<', position)) >= 0)
		{
			var element = OpeningElement(text, position);
			if (element < 0 || unclosed[element])
			{
				position++;
				continue;
			}

			var close = text.IndexOf(
				"</" + InvisibleElements[element],
				position,
				StringComparison.OrdinalIgnoreCase
			);
			var end = close < 0 ? -1 : text.IndexOf('>', close);
			if (end < 0)
			{
				unclosed[element] = true;
				position++;
				continue;
			}

			result ??= new System.Text.StringBuilder(text.Length);
			result.Append(text, copiedUpTo, position - copiedUpTo).Append(' ');
			copiedUpTo = position = end + 1;
		}

		return result is null
			? text
			: result.Append(text, copiedUpTo, text.Length - copiedUpTo).ToString();
	}

	/// <summary>Which invisible element opens at this '&lt;', or -1.</summary>
	private static int OpeningElement(string text, int position)
	{
		var name = position + 1;
		while (name < text.Length && char.IsWhiteSpace(text[name]))
		{
			name++;
		}

		for (var index = 0; index < InvisibleElements.Length; index++)
		{
			var element = InvisibleElements[index];
			var after = name + element.Length;
			if (
				after <= text.Length
				&& text.AsSpan(name, element.Length)
					.Equals(element, StringComparison.OrdinalIgnoreCase)
				&& (after == text.Length || !char.IsLetterOrDigit(text[after]))
			)
			{
				return index;
			}
		}

		return -1;
	}

	[GeneratedRegex(@"<\s*/\s*(?:td|th)\s*>", RegexOptions.IgnoreCase)]
	private static partial Regex CellRegex();

	[GeneratedRegex(
		@"<\s*(?:br\s*/?|/\s*(?:p|div|tr|li|h[1-6]|table|ul|ol))\s*>",
		RegexOptions.IgnoreCase
	)]
	private static partial Regex BlockRegex();

	/// <summary>
	/// A tag ends at its '&gt;' and cannot contain another '&lt;': otherwise a
	/// run of '&lt;' with no '&gt;' is rescanned to the end from each of them.
	/// </summary>
	[GeneratedRegex(@"<[^<>]*>")]
	private static partial Regex TagRegex();

	[GeneratedRegex(@"[^\S\n]+")]
	private static partial Regex HorizontalSpaceRegex();

	[GeneratedRegex(@"\s*\n\s*\n\s*")]
	private static partial Regex BlankLineRegex();
}
