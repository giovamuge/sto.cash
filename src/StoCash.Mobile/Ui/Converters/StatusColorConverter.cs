using System.Globalization;
using StoCash.Domain.Payments;

namespace StoCash.Mobile.Ui.Converters;

/// <summary>
/// A payment's state as the colour the console gives it, so a row can be read
/// before it is read. Shared for the same reason as MoneyConverter: it is
/// stateless, and a list allocates one per row otherwise.
/// </summary>
internal sealed class StatusColorConverter : IValueConverter
{
	internal static StatusColorConverter Instance { get; } = new();

	public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		value is PaymentStatus status ? Theme.ForStatus(status) : Theme.Ink.I600;

	public object ConvertBack(
		object? value,
		Type targetType,
		object? parameter,
		CultureInfo culture
	) => throw new NotSupportedException("A colour does not map back to a state.");
}
