using System.Text.RegularExpressions;

namespace StoCash.Email.Parsing.Text;

/// <summary>
/// The identifiers a notification carries: the free-text causale, the
/// provider's own movement id, and any sto.cash token hiding inside the
/// causale.
///
/// The token search inside the causale runs on an alphanumeric-only copy of
/// the text. Reference fields are exactly where a token gets mangled — typed
/// with a dash, split across a line, spaced into groups — and the strict
/// pattern used everywhere else would rather miss those than risk a false
/// positive on arbitrary prose. Confining the loose search to a field the user
/// filled in with a reference gives it back without that risk.
/// </summary>
internal static partial class ReferenceScanner
{
	public static string? FindCausale(string text) => FirstValue(CausaleRegex(), text);

	public static string? FindTransactionId(string text) => FirstValue(TransactionIdRegex(), text);

	public static string? FindTokenIn(string? reference)
	{
		if (string.IsNullOrEmpty(reference))
		{
			return null;
		}

		Span<char> compact = stackalloc char[Math.Min(reference.Length, 256)];
		var length = 0;
		foreach (var character in reference)
		{
			if (char.IsAsciiLetterOrDigit(character) && length < compact.Length)
			{
				compact[length++] = char.ToUpperInvariant(character);
			}
		}

		var match = LooseTokenRegex().Match(new string(compact[..length]));
		return match.Success ? match.Value : null;
	}

	private static string? FirstValue(Regex regex, string text)
	{
		var match = regex.Match(text);
		if (!match.Success)
		{
			return null;
		}

		var value = match.Groups["value"].Value.Trim().TrimEnd('.', ',', ';');
		return value.Length == 0 ? null : value;
	}

	[GeneratedRegex(
		@"(?:causale|descrizione|motivo|memo|note|payment reference|reference(?!\s*number)"
			+ @"|riferimento(?!\s*operazione)|description)\s*:?\s+(?<value>[^\r\n]{1,160})",
		RegexOptions.IgnoreCase
	)]
	private static partial Regex CausaleRegex();

	[GeneratedRegex(
		@"(?:trn|cro|t\.r\.n\.|id\s+transazione|id\s+operazione|transaction\s+id"
			+ @"|numero\s+operazione|riferimento\s+operazione|codice\s+operazione"
			+ @"|reference\s+number)\s*:?\s+(?<value>[A-Za-z0-9][A-Za-z0-9\-/\.]{4,40})",
		RegexOptions.IgnoreCase
	)]
	private static partial Regex TransactionIdRegex();

	[GeneratedRegex(@"PAY[0-9A-HJKMNPQRSTVWXYZ]{8}")]
	private static partial Regex LooseTokenRegex();
}
