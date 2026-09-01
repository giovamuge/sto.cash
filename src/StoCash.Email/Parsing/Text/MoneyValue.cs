using System.Globalization;

namespace StoCash.Email.Parsing.Text;

/// <summary>
/// Reads the number and the currency out of an amount as written, in either
/// convention: 1.250,00 and 1,250.00 are the same money.
///
/// The separator is decided by position, not by locale: when both appear the
/// last one is the decimal point, and when only one appears a trailing group
/// of exactly three digits is a thousands separator. That last rule is what
/// makes "1.250" read as one thousand two hundred and fifty; it is also its
/// own limitation, since nothing in the text distinguishes that from one point
/// two five zero — a form no bank uses, which is why the rule is safe here.
///
/// The digits are copied through a stack buffer, so the length is checked
/// against a constant before anything is reserved. An email body is
/// attacker-influenced, and sizing a stackalloc from it is a stack overflow —
/// which cannot be caught, takes the process down, and (since a failed cycle
/// leaves the mailbox checkpoint where it was) leaves the same message being
/// retried forever afterwards.
/// </summary>
internal static class MoneyValue
{
	/// <summary>
	/// Longer than any amount a bank writes, and short enough that the buffer
	/// below is provably small. The regex feeding this is bounded as well; this
	/// is the guarantee that does not depend on it.
	/// </summary>
	private const int MaxLength = 32;

	public static bool TryParse(string raw, out decimal value)
	{
		value = 0;
		if (raw.Length is 0 or > MaxLength)
		{
			return false;
		}

		var lastDot = raw.LastIndexOf('.');
		var lastComma = raw.LastIndexOf(',');
		var decimalIndex = -1;

		if (lastDot >= 0 && lastComma >= 0)
		{
			decimalIndex = Math.Max(lastDot, lastComma);
		}
		else if (lastDot >= 0 && raw.Length - lastDot - 1 != 3)
		{
			decimalIndex = lastDot;
		}
		else if (lastComma >= 0 && raw.Length - lastComma - 1 != 3)
		{
			decimalIndex = lastComma;
		}

		Span<char> digits = stackalloc char[raw.Length];
		var length = 0;
		for (var index = 0; index < raw.Length; index++)
		{
			if (char.IsAsciiDigit(raw[index]))
			{
				digits[length++] = raw[index];
			}
			else if (index == decimalIndex)
			{
				digits[length++] = '.';
			}
		}

		return decimal.TryParse(
			digits[..length],
			NumberStyles.AllowDecimalPoint,
			CultureInfo.InvariantCulture,
			out value
		);
	}

	/// <summary>
	/// Normalizes what was written next to the number to an ISO code. Symbols
	/// and spelled-out names are what notifications actually use; the matching
	/// layer only ever compares codes.
	/// </summary>
	public static string? NormalizeCurrency(string? written)
	{
		if (string.IsNullOrWhiteSpace(written))
		{
			return null;
		}

		return written.Trim() switch
		{
			"€" => "EUR",
			"$" => "USD",
			"£" => "GBP",
			"¥" => "JPY",
			var other when other.StartsWith("euro", StringComparison.OrdinalIgnoreCase) => "EUR",
			var other => other.ToUpperInvariant(),
		};
	}
}
