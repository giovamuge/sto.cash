using StoCash.Mobile.Ui.Localization;
#if !IOS
using MauiNavigationPage = Microsoft.Maui.Controls.NavigationPage;
#endif

namespace StoCash.Mobile.Ui.Navigation;

/// <summary>
/// The anatomy the HIG gives a modal task: its own bar naming the task, and a
/// Cancel — the system's own, on the leading edge, on iOS (NativeModal).
/// Cancelling something already typed asks first, with an action sheet that
/// offers to keep it.
/// </summary>
internal static class ModalBar
{
#if !IOS
	/// <summary>Android: the task in a MAUI NavigationPage, Cancel as a toolbar item.</summary>
	internal static MauiNavigationPage Wrap(ContentPage page, Func<bool> hasChanges)
	{
		var stack = new MauiNavigationPage(page)
		{
			BarBackgroundColor = Theme.Role.Background,
			BarTextColor = Theme.Role.Label,
			BackgroundColor = Theme.Role.Background,
		};
		page.ToolbarItems.Add(
			new ToolbarItem(
				Strings.Web("common.cancel"),
				null,
				async () => await CancelAsync(page, hasChanges)
			)
		);
		return stack;
	}
#endif

	internal static async Task CancelAsync(ContentPage page, Func<bool>? hasChanges)
	{
		if (hasChanges?.Invoke() == true)
		{
			var choice = await page.DisplayActionSheetAsync(
				Strings.Web("common.discardTitle"),
				Strings.Web("common.keepEditing"),
				Strings.Web("common.discardChanges")
			);
			if (choice != Strings.Web("common.discardChanges"))
			{
				return;
			}
		}

		await Nav.DismissAsync(page);
	}
}
