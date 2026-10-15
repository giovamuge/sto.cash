#if DEBUG
using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;
using NavigationPage = Microsoft.Maui.Controls.NavigationPage;
using Page = Microsoft.Maui.Controls.Page;

namespace StoCash.Mobile;

/// <summary>
/// Development only: dotnet/maui#20284 reproduced with .NET MAUI's own modal
/// navigation, for the report upstream. Routes "maui-sheet" (the style on
/// the page, as the documentation says — presented full screen) and
/// "maui-sheet-nav" (the style on the NavigationPage — presented as a sheet).
/// </summary>
internal static class MauiSheetRepro
{
	internal static Task ShowAsync(Page from, bool onNavigationPage)
	{
		var page = new ContentPage
		{
			Title = onNavigationPage ? "Style on NavigationPage" : "Style on ContentPage",
			Content = new Label
			{
				Text = "PageSheet requested",
				HorizontalOptions = LayoutOptions.Center,
				VerticalOptions = LayoutOptions.Center,
			},
		};
		var stack = new NavigationPage(page);

		if (onNavigationPage)
		{
			stack.On<iOS>().SetModalPresentationStyle(UIModalPresentationStyle.PageSheet);
		}
		else
		{
			page.On<iOS>().SetModalPresentationStyle(UIModalPresentationStyle.PageSheet);
		}

		var window = from.Window?.Page ?? from;
		return window.Navigation.PushModalAsync(stack);
	}
}
#endif
