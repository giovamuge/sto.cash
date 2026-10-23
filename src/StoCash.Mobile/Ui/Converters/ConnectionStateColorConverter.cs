using System.Globalization;
using StoCash.Domain.Notifications;

namespace StoCash.Mobile.Ui.Converters;

/// <summary>
/// Whether a source has proven it works. Connected is the affirmative colour,
/// Pending the waiting one — the same pairing the console uses for a payment
/// that is settled versus one that is not.
/// </summary>
internal sealed class ConnectionStateColorConverter : IValueConverter
{
	internal static ConnectionStateColorConverter Instance { get; } = new();

	public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		value switch
		{
			EmailConnectionState.Connected => Theme.Moss,
			EmailConnectionState.Pending => Theme.Honey,
			EmailConnectionState.Disconnected => Theme.Ember600,
			_ => Theme.Ink.I600,
		};

	public object ConvertBack(
		object? value,
		Type targetType,
		object? parameter,
		CultureInfo culture
	) => throw new NotSupportedException("A colour does not map back to a state.");
}
