using System.Text.RegularExpressions;
using StoCash.Domain.Payments;

namespace StoCash.Email.Parsing.Text;

/// <summary>
/// The identifiers a notification carries: the free-text causale, the
/// provider's own movement id, and any sto.cash token hiding inside the
/// causale.
/// </summary>
internal static partial class ReferenceScanner
{
	public static string? FindCausale(string text) => FirstValue(CausaleRegex(), text);

	public static string? FindTransactionId(string text) => FirstValue(TransactionIdRegex(), text);

	/// <summary>See <see cref="PaymentTokenText"/>, shared with the bank feed.</summary>
	public static string? FindTokenIn(string? reference) => PaymentTokenText.FindIn(reference);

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
}
