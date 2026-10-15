using System.Globalization;
#if IOS
using UIKit;
#endif

namespace StoCash.Mobile.Ui.Localization;

/// <summary>
/// Italian or English, as on the web console. On iOS the language is the
/// system's per-app choice (Settings › sto.cash › Language, available because
/// Info.plist declares both): the HIG asks apps not to keep a picker of their
/// own, and iOS relaunches the app in the new language. Elsewhere the choice
/// is kept here and applied at the next launch.
/// </summary>
internal static class AppLanguage
{
	private const string Key = "stocash.language";

	public static string Code =>
		CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en" ? "en" : "it";

	public static string Name => Code == "en" ? "English" : "Italiano";

	/// <summary>Once, before any text is read: a choice made on a platform without a system one.</summary>
	public static void ApplySaved()
	{
#if !IOS
		if (Preferences.Default.Get(Key, "") is { Length: > 0 } saved)
		{
			var culture = CultureInfo.GetCultureInfo(saved);
			CultureInfo.DefaultThreadCurrentUICulture = culture;
			CultureInfo.CurrentUICulture = culture;
		}
#endif
	}

	public static async Task ChooseAsync(Page page)
	{
#if IOS
		await Launcher.Default.OpenAsync(UIApplication.OpenSettingsUrlString);
		_ = page;
#else
		var choice = await page.DisplayActionSheetAsync(
			Strings.Web("common.language"),
			Strings.Web("common.cancel"),
			null,
			"Italiano",
			"English"
		);
		if (choice is "Italiano" or "English")
		{
			Preferences.Default.Set(Key, choice == "English" ? "en" : "it");
			await page.DisplayAlertAsync(Strings.Web("common.language"), choice, "OK");
		}
#endif
	}
}
