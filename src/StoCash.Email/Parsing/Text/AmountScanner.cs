using System.Text.RegularExpressions;

namespace StoCash.Email.Parsing.Text;

/// <summary>One money value as written, and where it was written.</summary>
internal readonly record struct AmountCandidate(decimal Value, string Currency, int Start, int End);

/// <summary>
/// Finds every amount in a text, not the first one. Which of them is the
/// transaction is decided afterwards, from the words around each — a bank mail
/// quoting a transfer, a fee and a balance offers three equally well-formed
/// amounts and no deterministic rule can rank them.
///
/// A currency marker is required, before or after the number. Without one
/// there is nothing separating an amount from an account suffix, a date part
/// or a reference number, and a scanner that guessed would hand the role
/// classifier candidates that are not amounts at all.
/// </summary>
internal static partial class AmountScanner
{
	public static List<AmountCandidate> Scan(string text)
	{
		var candidates = new List<AmountCandidate>();

		foreach (Match match in AmountRegex().Matches(text))
		{
			var written =
				match.Groups["post"].Success ? match.Groups["post"].Value
				: match.Groups["pre"].Success ? match.Groups["pre"].Value
				: null;

			var currency = MoneyValue.NormalizeCurrency(written);
			if (currency is null || !MoneyValue.TryParse(match.Groups["num"].Value, out var value))
			{
				continue;
			}

			candidates.Add(
				new AmountCandidate(value, currency, match.Index, match.Index + match.Length)
			);
		}

		return candidates;
	}

	[GeneratedRegex(
		@"(?:(?<pre>€|\$|£|¥|\b(?:EUR|USD|GBP|CHF|JPY|SEK|NOK|DKK|PLN|CAD|AUD)\b)\s{0,2})?"
			+ @"(?<!\d)(?<num>\d{1,3}(?:\.\d{3}){1,6}(?:,\d{1,2})?"
			+ @"|\d{1,3}(?:,\d{3}){1,6}(?:\.\d{1,2})?"
			+ @"|\d{1,19}(?:[.,]\d{1,2})?)(?![\d])"
			+ @"(?:\s{0,2}(?<post>€|\$|£|¥|\b(?:EUR(?:OS?)?|USD|GBP|CHF|JPY|SEK|NOK|DKK|PLN|CAD"
			+ @"|AUD)\b))?",
		RegexOptions.IgnoreCase
	)]
	private static partial Regex AmountRegex();
}
