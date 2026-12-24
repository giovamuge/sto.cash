using System.Text.RegularExpressions;

namespace StoCash.Domain.Payments;

/// <summary>
/// Finding a sto.cash token in a reference someone typed — a bank transfer's
/// causale, an email's description — shared by every evidence source so they
/// cannot disagree on what counts as a token.
///
/// The search runs on an alphanumeric-only copy of the text. Reference fields
/// are exactly where a token gets mangled — typed with a dash, split across a
/// line, spaced into groups — and a strict pattern would rather miss those
/// than risk a false positive on arbitrary prose. Confining the loose search
/// to a field the payer filled in with a reference gives it back without that
/// risk.
///
/// The copy is capped before the buffer is reserved: the reference comes from
/// whoever sent the money or the mail, and must never size a stack buffer.
/// </summary>
public static partial class PaymentTokenText
{
	private const int MaxScanned = 256;

	public static string? FindIn(string? reference)
	{
		if (string.IsNullOrEmpty(reference))
		{
			return null;
		}

		Span<char> compact = stackalloc char[MaxScanned];
		var length = 0;
		foreach (var character in reference)
		{
			if (length == compact.Length)
			{
				break;
			}

			if (char.IsAsciiLetterOrDigit(character))
			{
				compact[length++] = char.ToUpperInvariant(character);
			}
		}

		var match = LooseTokenRegex().Match(new string(compact[..length]));
		return match.Success ? match.Value : null;
	}

	[GeneratedRegex(@"PAY[0-9A-HJKMNPQRSTVWXYZ]{8}")]
	private static partial Regex LooseTokenRegex();
}
