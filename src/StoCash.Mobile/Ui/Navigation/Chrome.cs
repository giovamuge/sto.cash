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
/// How the native bars are dressed.
///
/// The bars take the page's own background rather than a tint of their own:
/// with a large title, a differently-coloured strip above the content reads as
/// a gap rather than as chrome, and iOS separates them with a hairline once
/// something scrolls under instead of with a fill. UIKit draws that hairline
/// itself, which is one more thing that used to be hand-built here.
/// </summary>
internal static class Chrome
{
	/// <summary>
	/// Wraps a screen in the platform's navigation controller, with large
	/// titles on. iOS shrinks the title into the bar as the content scrolls,
	/// restores it on the way back, and brings the interactive swipe-back
	/// gesture with it — none of which is reproducible from managed code.
	/// </summary>
	internal static MauiNavigationPage Stack(Screen root)
	{
		var stack = new MauiNavigationPage(root)
		{
			BarBackgroundColor = Theme.Paper.P100,
			BarTextColor = Theme.Ink.Default,
			BackgroundColor = Theme.Paper.P100,
		};

		stack.On<iOS>().SetPrefersLargeTitles(true);
		root.On<iOS>().SetLargeTitleDisplay(LargeTitleDisplayMode.Always);

		return stack;
	}

	/// <summary>
	/// A pushed screen is a detail of the one it came from, so its title stays
	/// compact — the large title belongs to the root of a section, not to
	/// every step inside it. This is UIKit's own convention, expressed by
	/// Automatic, which inherits the collapsed state from the parent.
	/// </summary>
	internal static TPage Detail<TPage>(TPage page)
		where TPage : MauiPage
	{
		page.On<iOS>().SetLargeTitleDisplay(LargeTitleDisplayMode.Never);
		return page;
	}

	/// <summary>The section bar, as the platform's own tab controller.</summary>
	internal static MauiTabbedPage Sections(params MauiNavigationPage[] sections)
	{
		var tabs = new MauiTabbedPage
		{
			BarBackgroundColor = Theme.Paper.P100,
			SelectedTabColor = Theme.Ink.Default,
			UnselectedTabColor = Theme.Ink.I600,
			BackgroundColor = Theme.Paper.P100,
		};

		foreach (var section in sections)
		{
			tabs.Children.Add(section);
		}

		return tabs;
	}
}
