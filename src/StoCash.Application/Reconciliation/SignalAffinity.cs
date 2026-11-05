using System.Globalization;
using System.Text;

namespace StoCash.Application.Reconciliation;

/// <summary>
/// The two comparisons that cannot be equality checks.
///
/// Names arrive spelled however the bank felt like spelling them — reordered,
/// abbreviated, accented or not, with the company suffix present or missing —
/// so they are compared as sets of words rather than as strings.
///
/// A token in a causale is compared by position because that is how it
/// degrades: somebody retypes it and drops or transposes a character. The
/// exact pattern deliberately misses those, and here a near miss is still
/// evidence — just not proof, which is why it feeds a weight rather than the
/// token path.
/// </summary>
internal static class SignalAffinity
{
	/// <summary>Below this, two names are unrelated rather than weakly similar.</summary>
	private const double NameFloor = 0.5;

	/// <summary>Below this, a candidate token is a different token, not a mistyped one.</summary>
	private const double TokenFloor = 0.75;

	/// <summary>
	/// The notification's words are split once by the caller
	/// (<see cref="Words"/>), not once per candidate.
	/// </summary>
	public static double CompareNames(HashSet<string> leftWords, string right)
	{
		var rightWords = Words(right);
		if (leftWords.Count == 0 || rightWords.Count == 0)
		{
			return 0;
		}

		var shared = leftWords.Count(rightWords.Contains);
		var affinity = (double)shared / Math.Max(leftWords.Count, rightWords.Count);
		return affinity < NameFloor ? 0 : affinity;
	}

	/// <summary>
	/// Best positional agreement between the token and any window of the same
	/// length in the reference, which the caller has already reduced with
	/// <see cref="Compact"/>. Null when the reference holds nothing
	/// token-shaped at all, which is not a failed comparison but an absent one.
	/// </summary>
	public static double? CompareToken(string compact, string token)
	{
		if (token.Length == 0 || !compact.Contains("PAY", StringComparison.Ordinal))
		{
			return null;
		}

		var best = 0d;
		for (var offset = 0; offset + token.Length <= compact.Length; offset++)
		{
			var matched = 0;
			for (var index = 0; index < token.Length; index++)
			{
				if (compact[offset + index] == token[index])
				{
					matched++;
				}
			}

			best = Math.Max(best, (double)matched / token.Length);
		}

		return best < TokenFloor ? 0 : best;
	}

	public static HashSet<string> Words(string value)
	{
		var words = new HashSet<string>(StringComparer.Ordinal);
		var builder = new StringBuilder(value.Length);

		foreach (var character in value.Normalize(NormalizationForm.FormD))
		{
			if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
			{
				continue;
			}

			if (char.IsLetterOrDigit(character))
			{
				builder.Append(char.ToUpperInvariant(character));
				continue;
			}

			Flush(words, builder);
		}

		Flush(words, builder);
		return words;
	}

	private static void Flush(HashSet<string> words, StringBuilder builder)
	{
		if (builder.Length > 1)
		{
			words.Add(builder.ToString());
		}

		builder.Clear();
	}

	public static string Compact(string value)
	{
		var builder = new StringBuilder(value.Length);
		foreach (var character in value)
		{
			if (char.IsAsciiLetterOrDigit(character))
			{
				builder.Append(char.ToUpperInvariant(character));
			}
		}

		return builder.ToString();
	}
}
