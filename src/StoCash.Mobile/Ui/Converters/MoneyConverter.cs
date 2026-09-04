using System.Globalization;

namespace StoCash.Mobile.Ui.Converters;

/// <summary>
/// A decimal as money, in the reader's own convention: 1.234,56 € here,
/// €1,234.56 elsewhere.
///
/// A converter rather than a formatted property on the view model, because the
/// amount is already the right type and the view model has no business knowing
/// how a locale writes a thousands separator. One instance is shared: it holds
/// no state, and a converter allocated per row is an allocation per row.
/// </summary>
internal sealed class MoneyConverter : IValueConverter
{
	internal static MoneyConverter Instance { get; } = new();

	public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		value is decimal amount ? amount.ToString("C2", culture) : string.Empty;

	public object ConvertBack(
		object? value,
		Type targetType,
		object? parameter,
		CultureInfo culture
	) => throw new NotSupportedException("Money is displayed, never edited through this binding.");
}
