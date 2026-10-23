using System.Globalization;

namespace StoCash.Mobile.Ui;

/// <summary>
/// An amount in its own currency, written the reader's way — "24,50 €" on an
/// Italian phone. A culture's currency format would print euros for every
/// payment, whatever it was asked in.
/// </summary>
internal static class Money
{
	public static string Format(decimal amount, string currency)
	{
		var culture = CultureInfo.CurrentCulture;
		var number = amount.ToString("N2", culture);
		return currency == "EUR" ? $"{number} €" : $"{number} {currency}";
	}

	public static string Date(DateOnly date) =>
		date.ToString("d MMMM yyyy", CultureInfo.CurrentCulture);

	public static string DateTime(DateTimeOffset when) =>
		when.ToLocalTime().ToString("d MMM yyyy, HH:mm", CultureInfo.CurrentCulture);
}
