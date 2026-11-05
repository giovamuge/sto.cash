using System.Globalization;

namespace StoCash.Mobile.Client.Rules;

/// <summary>
/// Reads an amount the way the person in front of the keyboard writes it —
/// the same rule as the web console's parseAmount. An Italian types "42,50";
/// both separators are accepted, and when a string carries both, the later one
/// is the decimal point and the other a thousands group.
/// </summary>
public static class AmountParser
{
	private const int MaxLength = 24;

	/// <summary>
	/// Positive amounts with at most two decimals; null for anything else.
	/// Never rounded: "1,999" or "1.234" could be a thousand or a typo, and
	/// guessing either way asks for the wrong amount.
	/// </summary>
	public static decimal? Parse(string? input)
	{
		var text = string.Concat((input ?? string.Empty).Where(c => !char.IsWhiteSpace(c)));
		if (text.Length is 0 or > MaxLength)
		{
			return null;
		}

		foreach (var character in text)
		{
			if (!char.IsAsciiDigit(character) && character is not ('.' or ','))
			{
				return null;
			}
		}

		var at = Math.Max(text.LastIndexOf(','), text.LastIndexOf('.'));
		var integer = text;
		var fraction = string.Empty;
		if (at >= 0)
		{
			var separator = text[at];
			integer = text[..at];
			fraction = text[(at + 1)..];

			// A second decimal separator ("1.234.567", "4,,5") is no amount.
			if (integer.Contains(separator, StringComparison.Ordinal))
			{
				return null;
			}

			integer = integer.Replace(separator == ',' ? "." : ",", "", StringComparison.Ordinal);
		}

		if (
			integer.Length == 0
			|| !integer.All(char.IsAsciiDigit)
			|| (at >= 0 && (fraction.Length is 0 or > 2 || !fraction.All(char.IsAsciiDigit)))
		)
		{
			return null;
		}

		var value = decimal.Parse(
			fraction.Length == 0 ? integer : $"{integer}.{fraction}",
			NumberStyles.AllowDecimalPoint,
			CultureInfo.InvariantCulture
		);
		return value > 0 ? value : null;
	}
}
