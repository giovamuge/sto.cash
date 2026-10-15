using StoCash.Mobile.Client;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.Views;

namespace StoCash.Mobile.Services;

/// <summary>Development only: opening signed in on a chosen tab and screen.</summary>
internal sealed partial class SessionGate
{
#if DEBUG
	/// <summary>Development only: opens a named screen on top of the chosen tab.</summary>
	internal Func<string, Page, Task>? DebugRoute { get; set; }

	private Page DebugSignedIn(int tab, string? route)
	{
		var page = SignedIn();
		async Task OpenAsync(Page top)
		{
			// Once, after the first appearance has settled.
			try
			{
				await Task.Delay(600);
				if (route is { Length: > 0 } && DebugRoute is { } open)
				{
					await open(route, top);
				}
			}
			catch (Exception failure)
			{
				Console.WriteLine($"stocash: debug route {route} failed: {failure}");
			}
		}

#if IOS
		var root = (NativeRoot)page;
		root.Attached += controller =>
		{
			if (controller is UIKit.UITabBarController tabs)
			{
				tabs.SelectedIndex = (nint)Math.Clamp(tab, 0, tabs.ViewControllers!.Length - 1);
			}
			root.Dispatcher.Dispatch(() =>
			{
				if (root.TopPage is { } top)
				{
					_ = OpenAsync(top);
				}
			});
		};
#else
		var tabs = (TabbedPage)page;
		tabs.CurrentPage = tabs.Children[Math.Clamp(tab, 0, tabs.Children.Count - 1)];
		async void OpenOnce(object? sender, EventArgs args)
		{
			tabs.Appearing -= OpenOnce;
			await OpenAsync(((NavigationPage)tabs.CurrentPage).CurrentPage);
		}
		tabs.Appearing += OpenOnce;
#endif
		return page;
	}
#endif
}
