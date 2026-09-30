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
	/// <summary>Positive amounts only; null for anything else.</summary>
	public static decimal? Parse(string? input)
	{
		var text = (input ?? string.Empty).Replace(" ", "", StringComparison.Ordinal).Trim();
		if (text.Length is 0 or > 24)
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

		var lastComma = text.LastIndexOf(',');
		var lastDot = text.LastIndexOf('.');
		string normalized;

		if (lastComma >= 0 && lastDot >= 0)
		{
			var decimalIsComma = lastComma > lastDot;
			normalized = text.Replace(decimalIsComma ? "." : ",", "", StringComparison.Ordinal);
			if (decimalIsComma)
			{
				normalized = normalized.Replace(',', '.');
			}
		}
		else
		{
			normalized = text.Replace(',', '.');
		}

		return
			decimal.TryParse(
				normalized,
				NumberStyles.AllowDecimalPoint,
				CultureInfo.InvariantCulture,
				out var value
			)
			&& value > 0
			? decimal.Round(value, 2)
			: null;
	}
}
