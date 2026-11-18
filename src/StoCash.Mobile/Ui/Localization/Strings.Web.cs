using System.Globalization;
using StoCash.Mobile.Client.Rules;

namespace StoCash.Mobile.Ui.Localization;

/// <summary>
/// The console's own words. Every screen the app shares with the web reads its
/// text from the web's catalogue (see <see cref="MessageCatalog"/>), so the
/// two products say the same thing in the same way, and a fix to the copy is
/// made once. The table in Strings.cs remains for the few screens only the app
/// has, like signing in on a phone.
/// </summary>
internal static partial class Strings
{
	public static string Web(string key, params ReadOnlySpan<(string Name, object Value)> values) =>
		MessageCatalog.For(CultureInfo.CurrentUICulture).Get(key, values);
}
