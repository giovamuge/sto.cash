using System.Text.RegularExpressions;

namespace StoCash.Application.NotificationSources;

/// <summary>
/// Derives amount/IBAN/token/debtor labels from an ExtractionTemplate's
/// pasted BodyText, e.g. "Importo: {{amount}}" -> AmountLabel "Importo:".
/// Each placeholder's label is the trimmed text since the more recent of (the
/// last newline before it) or (the end of the previous recognized
/// placeholder) — i.e. bounded to the current line/gap, never the whole
/// pasted document. This keeps a derived label robust even when the rest of
/// the pasted example (dates, names, running numbers) varies between real
/// emails.
///
/// Compilation runs once per template per ingestion cycle, so the scan is span-based:
/// <see cref="Regex.EnumerateMatches(ReadOnlySpan{char})"/> allocates no Match
/// objects, and a placeholder name is compared in place. The only strings
/// allocated are the labels actually returned.
///
/// Only label strings are derived here. Turning a label into a matching regex
/// stays in the Email layer's field matcher, reused as-is for both
/// manually-typed labels and these derived ones, so the whitespace-tolerant
/// escaping logic exists in exactly one place.
/// </summary>
public static partial class ExtractionTemplateCompiler
{
	private const int DelimiterLength = 2;

	public static CompiledTemplateLabels Compile(string bodyText)
	{
		string? amountLabel = null;
		string? ibanLabel = null;
		string? tokenLabel = null;
		string? debtorLabel = null;
		var foundAny = false;
		var previousEnd = 0;

		var body = bodyText.AsSpan();

		foreach (var match in PlaceholderRegex().EnumerateMatches(body))
		{
			var name = body.Slice(
				match.Index + DelimiterLength,
				match.Length - (DelimiterLength * 2)
			);

			var kind = Classify(name);
			if (kind == PlaceholderKind.Unknown)
			{
				throw new ArgumentException(
					$"Unrecognized placeholder {{{{{name}}}}}. Supported placeholders: "
						+ "{{amount}}, {{iban}}, {{token}}, {{debtor}}."
				);
			}

			foundAny = true;

			var label = ResolveLabel(body, match.Index, previousEnd);

			switch (kind)
			{
				case PlaceholderKind.Amount:
					amountLabel = label;
					break;
				case PlaceholderKind.Iban:
					ibanLabel = label;
					break;
				case PlaceholderKind.Token:
					tokenLabel = label;
					break;
				case PlaceholderKind.Debtor:
					debtorLabel = label;
					break;
			}

			previousEnd = match.Index + match.Length;
		}

		if (!foundAny)
		{
			throw new ArgumentException(
				"Template must contain at least one of {{amount}}, {{iban}}, {{token}}, "
					+ "{{debtor}}."
			);
		}

		return new CompiledTemplateLabels(amountLabel, ibanLabel, tokenLabel, debtorLabel);
	}

	private static PlaceholderKind Classify(ReadOnlySpan<char> name)
	{
		const StringComparison Comparison = StringComparison.OrdinalIgnoreCase;

		if (name.Equals("amount", Comparison))
		{
			return PlaceholderKind.Amount;
		}

		if (name.Equals("iban", Comparison))
		{
			return PlaceholderKind.Iban;
		}

		if (name.Equals("token", Comparison))
		{
			return PlaceholderKind.Token;
		}

		if (name.Equals("debtor", Comparison))
		{
			return PlaceholderKind.Debtor;
		}

		return PlaceholderKind.Unknown;
	}

	/// <summary>
	/// The label is whatever precedes the placeholder on its own line, never
	/// reaching back past the previous placeholder.
	/// </summary>
	private static string? ResolveLabel(
		ReadOnlySpan<char> body,
		int placeholderIndex,
		int previousEnd
	)
	{
		var searchEnd = placeholderIndex - 1;
		var lineStart = searchEnd < 0 ? 0 : body[..placeholderIndex].LastIndexOf('\n') + 1;
		var gapStart = Math.Max(lineStart, previousEnd);
		var label = body[gapStart..placeholderIndex].Trim();

		return label.Length == 0 ? null : label.ToString();
	}

	private enum PlaceholderKind
	{
		Unknown,
		Amount,
		Iban,
		Token,
		Debtor,
	}

	[GeneratedRegex(@"\{\{\w+\}\}")]
	private static partial Regex PlaceholderRegex();
}
