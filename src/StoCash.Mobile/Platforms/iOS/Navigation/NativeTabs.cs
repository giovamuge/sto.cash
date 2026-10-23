using Microsoft.Maui.Platform;
using UIKit;
using MauiPage = Microsoft.Maui.Controls.Page;

namespace StoCash.Mobile.Ui.Navigation;

/// <summary>
/// The sections as the system's own tab bar: one native stack per tab, SF
/// Symbols at body size (HIG: filled variants), titles from the console's
/// words. Each stack keeps its own position, as the platform's model has it.
/// </summary>
internal static class NativeTabs
{
	internal static UITabBarController Create(
		params (MauiPage Root, string Title, string Symbol)[] sections
	)
	{
		var size = UIImageSymbolConfiguration.Create(
			UIFontTextStyle.Body,
			UIImageSymbolScale.Medium
		);
		var stacks = new UIViewController[sections.Length];
		for (var index = 0; index < sections.Length; index++)
		{
			var (root, title, symbol) = sections[index];
			var stack = NativeStack.Create(root);
			stack.TabBarItem = new UITabBarItem(title, UIImage.GetSystemImage(symbol, size), index);
			stacks[index] = stack;
		}

		var tabs = new UITabBarController();
		tabs.SetViewControllers(stacks, false);
		tabs.TabBar.TintColor = Theme.Role.Label.ToPlatform();
		return tabs;
	}
}
