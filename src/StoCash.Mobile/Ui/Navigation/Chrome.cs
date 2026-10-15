using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;
// The iOSSpecific namespace declares a NavigationPage, a Page and a TabbedPage
// of its own — they hold the platform extension methods — and importing it
// unqualified makes every one of those names ambiguous. Aliased rather than
// dropped, because the extensions are the whole reason it is imported.
using MauiNavigationPage = Microsoft.Maui.Controls.NavigationPage;
using MauiPage = Microsoft.Maui.Controls.Page;
using MauiTabbedPage = Microsoft.Maui.Controls.TabbedPage;

namespace StoCash.Mobile.Ui.Navigation;

/// <summary>
/// How a page sits in its stack. On iOS the stacks are UIKit's own
/// (NativeStack, NativeTabs); the MAUI containers here are what the other
/// platforms use.
/// </summary>
internal static class Chrome
{
	/// <summary>Android: a section's MAUI navigation stack, in the page's colour.</summary>
	internal static MauiNavigationPage Stack(Screen root) =>
		new(root)
		{
			BarBackgroundColor = Theme.Role.Background,
			BarTextColor = Theme.Role.Label,
			BackgroundColor = Theme.Role.Background,
		};

	/// <summary>
	/// A pushed screen is a detail of the one it came from, so its title stays
	/// compact — the large title belongs to the root of a section, not to
	/// every step inside it. Read by the native stack on iOS (PageController).
	/// </summary>
	internal static TPage Detail<TPage>(TPage page)
		where TPage : MauiPage
	{
		page.On<iOS>().SetLargeTitleDisplay(LargeTitleDisplayMode.Never);
		return page;
	}

	/// <summary>Android: the section bar, as MAUI's tab container.</summary>
	internal static MauiTabbedPage Sections(params MauiNavigationPage[] sections)
	{
		var tabs = new MauiTabbedPage
		{
			BarBackgroundColor = Theme.Role.Background,
			SelectedTabColor = Theme.Role.Label,
			UnselectedTabColor = Theme.Role.Tertiary,
			BackgroundColor = Theme.Role.Background,
		};

		foreach (var section in sections)
		{
			tabs.Children.Add(section);
		}

		return tabs;
	}
}
