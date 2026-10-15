using Microsoft.Maui.Platform;
using UIKit;
using MauiPage = Microsoft.Maui.Controls.Page;

namespace StoCash.Mobile.Ui.Navigation;

/// <summary>
/// A plain UINavigationController holding MAUI pages, dressed once: large
/// titles, a transparent bar over the system's scroll edge effect, no
/// hairline, the app's fonts.
/// The appearances are set before the bar is ever shown and never touched
/// again — editing them while a page appears is what used to make the large
/// title vanish.
/// </summary>
internal static class NativeStack
{
	internal static UINavigationController Create(MauiPage root, bool largeTitles = true)
	{
		var stack = new UINavigationController(new PageController(root));
		Dress(stack.NavigationBar, largeTitles);
		return stack;
	}

	internal static void Dress(UINavigationBar bar, bool largeTitles)
	{
		bar.PrefersLargeTitles = largeTitles;
		bar.TintColor = Theme.Role.Label.ToPlatform();

		var ink = Theme.Role.Label.ToPlatform();
		var title = new UIStringAttributes
		{
			ForegroundColor = ink,
			Font = UIFont.FromName(Theme.Type.SansBold, (nfloat)Theme.TextSize.Headline),
		};
		var large = new UIStringAttributes
		{
			ForegroundColor = ink,
			Font = UIFont.FromName(Theme.Type.SansBold, (nfloat)Theme.TextSize.LargeTitle),
		};

		// Transparent in both states: on iOS 26 the system draws its own scroll
		// edge effect — the content fading out under the bar as it scrolls —
		// and any fill of ours would cover it.
		var appearance = new UINavigationBarAppearance();
		appearance.ConfigureWithTransparentBackground();
		appearance.TitleTextAttributes = title;
		appearance.LargeTitleTextAttributes = large;

		bar.StandardAppearance = appearance;
		bar.CompactAppearance = appearance;
		bar.ScrollEdgeAppearance = appearance;
		bar.CompactScrollEdgeAppearance = appearance;
	}

	/// <summary>The controller everything new is presented from.</summary>
	internal static UIViewController? Top()
	{
		var top = NativeRoot.Current?.Handler is IPlatformViewHandler { ViewController: { } root }
			? root
			: null;
		while (top?.PresentedViewController is { } presented)
		{
			top = presented;
		}
		return top;
	}
}
