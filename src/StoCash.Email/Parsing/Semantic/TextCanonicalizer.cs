using System.Globalization;
using System.Text;

namespace StoCash.Email.Parsing.Semantic;

/// <summary>
/// Reduces a fragment of a notification to the only thing the semantic model
/// looks at: lowercase, accent-free letters separated by single spaces.
///
/// Digits and punctuation are dropped on purpose. Every number in a
/// notification is already located and parsed deterministically before this
/// runs, so leaving them in would only add features that differ between two
/// otherwise identical sentences. Dropping accents and splitting on
/// apostrophes is what makes "l'importo", "l importo" and "limporto" land on
/// the same features.
/// </summary>
internal static class TextCanonicalizer
{
	public static string Canonicalize(string text)
	{
		var decomposed = text.Normalize(NormalizationForm.FormD);
		var builder = new StringBuilder(decomposed.Length);
		var pendingSpace = false;

		foreach (var character in decomposed)
		{
			if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
			{
				continue;
			}

			if (char.IsLetter(character))
			{
				if (pendingSpace && builder.Length > 0)
				{
					builder.Append(' ');
				}

				builder.Append(char.ToLowerInvariant(character));
				pendingSpace = false;
				continue;
			}

			pendingSpace = true;
		}

		return builder.ToString();
	}
}
