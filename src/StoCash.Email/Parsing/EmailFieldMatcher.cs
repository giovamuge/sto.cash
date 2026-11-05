using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace StoCash.Email.Parsing;

/// <summary>
/// Every regex the deterministic parser uses, in one place: the built-in
/// generic patterns and the machinery that turns a user-configured label into
/// a matching pattern.
///
/// A label comes from configuration, so its regex cannot be produced by the
/// [GeneratedRegex] source generator (which needs a compile-time pattern) and
/// is built at runtime instead. Built instances are cached: labels are stable
/// across poll cycles, so recompiling the same pattern on every message would
/// be pure waste. The cache is bounded — labels are operator-configured, but a
/// cap keeps a misconfiguration from growing it without limit.
/// </summary>
public static partial class EmailFieldMatcher
{
	private const string AmountValuePattern =
		@"(?<amount>\d+(?:[.,]\d{1,2})?)\s*(?<currency>[A-Za-z]{3})";
	private const string IbanValuePattern = @"(?<iban>[A-Z]{2}\d{2}[A-Z0-9]{11,30})";
	private const string TokenValuePattern = @"(?<token>PAY-?[0-9A-HJKMNPQRSTVWXYZ]{8})";
	private const string DebtorValuePattern = @"(?<debtor>[^\r\n]+)";

	private const int MaxCachedLabelPatterns = 512;

	private static readonly ConcurrentDictionary<
		(string Label, string Pattern),
		Regex
	> LabelRegexCache = new();

	public static Match MatchAmount(string text, IReadOnlyList<string> labels) =>
		MatchLabeled(text, labels, AmountValuePattern, AmountRegex());

	public static Match MatchToken(string text, IReadOnlyList<string> labels) =>
		MatchLabeled(text, labels, TokenValuePattern, TokenRegex());

	public static Match MatchDebtor(string text, IReadOnlyList<string> labels) =>
		MatchLabeled(text, labels, DebtorValuePattern, DebtorRegex());

	/// <summary>
	/// IBANs are matched against a space-free copy of the text, since bank
	/// documents routinely print them in four-character groups.
	/// </summary>
	public static Match MatchIban(string text, IReadOnlyList<string> labels) =>
		MatchLabeled(text.Replace(" ", ""), labels, IbanValuePattern, IbanRegex());

	public static Match MatchProvider(string text) => ProviderRegex().Match(text);

	/// <summary>
	/// Configured labels are tried in order and the built-in generic pattern
	/// is the fallback, so a misconfigured label never makes extraction
	/// strictly worse than configuring none at all.
	/// </summary>
	private static Match MatchLabeled(
		string text,
		IReadOnlyList<string> labels,
		string valuePattern,
		Regex fallback
	)
	{
		for (var index = 0; index < labels.Count; index++)
		{
			var match = GetLabelRegex(labels[index], valuePattern).Match(text);
			if (match.Success)
			{
				return match;
			}
		}

		return fallback.Match(text);
	}

	private static Regex GetLabelRegex(string label, string valuePattern)
	{
		var key = (label, valuePattern);
		if (LabelRegexCache.TryGetValue(key, out var cached))
		{
			return cached;
		}

		var regex = BuildLabelRegex(label, valuePattern);
		if (LabelRegexCache.Count < MaxCachedLabelPatterns)
		{
			LabelRegexCache.TryAdd(key, regex);
		}

		return regex;
	}

	/// <summary>
	/// Internal whitespace in the label becomes \s* so it still matches after
	/// IBAN matching strips spaces from the source text.
	///
	/// Non-backtracking: the label is the owner's and the text an attacker's,
	/// so the match must be linear in the text whatever the two contain. The
	/// patterns use nothing that engine lacks (no lookaround, no backreference).
	/// </summary>
	private static Regex BuildLabelRegex(string label, string valuePattern)
	{
		var parts = label.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		var escaped = string.Join(@"\s*", parts.Select(Regex.Escape));

		return new Regex(
			$@"{escaped}:?\s*{valuePattern}",
			RegexOptions.CultureInvariant | RegexOptions.NonBacktracking
		);
	}

	[GeneratedRegex(@"(?<token>PAY-?[0-9A-HJKMNPQRSTVWXYZ]{8})")]
	private static partial Regex TokenRegex();

	[GeneratedRegex(
		@"(?:Amount|Importo):\s*(?<amount>\d+(?:[.,]\d{1,2})?)\s*(?<currency>[A-Za-z]{3})"
	)]
	private static partial Regex AmountRegex();

	[GeneratedRegex(@"Provider:\s*(?<provider>\S+)")]
	private static partial Regex ProviderRegex();

	[GeneratedRegex(@"(?<iban>[A-Z]{2}\d{2}[A-Z0-9]{11,30})")]
	private static partial Regex IbanRegex();

	[GeneratedRegex(@"(?:Ordinante|Mittente):\s*(?<debtor>[^\r\n]+)")]
	private static partial Regex DebtorRegex();
}
