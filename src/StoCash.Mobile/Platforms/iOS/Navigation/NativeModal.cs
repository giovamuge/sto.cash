using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;
using Microsoft.Maui.Platform;
using UIKit;
using MauiPage = Microsoft.Maui.Controls.Page;
using MauiStyle = Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific.UIModalPresentationStyle;
using UIModalPresentationStyle = UIKit.UIModalPresentationStyle;

namespace StoCash.Mobile.Ui.Navigation;

/// <summary>
/// A modal task in its own native stack, presented in the style the page
/// declares (the app's modals declare the page sheet): the task's name as
/// a compact title, Cancel on the leading edge (HIG, Sheets), and a swipe down
/// to close. A swipe with something typed is refused and asks instead, the
/// same action sheet as Cancel (<see cref="ModalBar.CancelAsync"/>).
///
/// A sheet leaves the page underneath on screen, so UIKit tells it nothing on
/// either side. It is told here: it disappears when the sheet opens and
/// appears again when it closes, however it closed — which is when Requests
/// re-reads and opens what the sheet created.
/// </summary>
internal static partial class NativeModal
{
	internal static async Task PresentAsync(
		ContentPage page,
		Func<bool>? hasChanges,
		(string Label, Func<Task> Run)? done = null
	)
	{
		var host = new PageController(page);
		host.NavigationItem.LargeTitleDisplayMode = UINavigationItemLargeTitleDisplayMode.Never;
		host.NavigationItem.LeftBarButtonItem = new UIBarButtonItem(
			UIBarButtonSystemItem.Cancel,
			async (_, _) => await ModalBar.CancelAsync(page, hasChanges)
		);
		if (done is { } action)
		{
			host.NavigationItem.RightBarButtonItem = new UIBarButtonItem(
				action.Label,
				UIBarButtonItemStyle.Done,
				async (_, _) => await action.Run()
			)
			{
				// The app's accent rather than the system blue, as everywhere else.
				TintColor = Theme.Role.Accent.ToPlatform(),
			};
		}

		var style = StyleOf(page);
		var stack = new SheetStack(host) { ModalPresentationStyle = style };
		var sheet =
			style is UIModalPresentationStyle.PageSheet or UIModalPresentationStyle.FormSheet;
		stack.ModalPresentationCapturesStatusBarAppearance = sheet;
		NativeStack.Dress(stack.NavigationBar, largeTitles: false);

		var below = NativeRoot.Current?.TopPage;
		stack.PresentationController!.Delegate = new Sheet(page, hasChanges, below, sheet);
		if (NativeStack.Top() is not { } presenter)
		{
			return;
		}

		if (below is not null)
		{
			((IPageController)below).SendDisappearing();
		}

		var shown = new TaskCompletionSource();
		presenter.PresentViewController(stack, true, shown.SetResult);
		if (sheet)
		{
			SheetBackdrop.Recede(stack);
		}
		await shown.Task;
	}

	/// <summary>
	/// The style the page declares with
	/// <c>On&lt;iOS&gt;().SetModalPresentationStyle(...)</c>. It is the page's
	/// own, and UIKit reads it from the controller it presents — here the
	/// native stack around the page, so it is carried over to that.
	/// </summary>
	private static UIModalPresentationStyle StyleOf(ContentPage page) =>
		page.On<iOS>().ModalPresentationStyle() switch
		{
			MauiStyle.PageSheet => UIModalPresentationStyle.PageSheet,
			MauiStyle.FormSheet => UIModalPresentationStyle.FormSheet,
			MauiStyle.OverFullScreen => UIModalPresentationStyle.OverFullScreen,
			MauiStyle.Automatic => UIModalPresentationStyle.Automatic,
			MauiStyle.Popover => UIModalPresentationStyle.Popover,
			_ => UIModalPresentationStyle.FullScreen,
		};

	/// <summary>Closes the sheet the page is in, whichever page of it this is.</summary>
	internal static async Task DismissAsync(MauiPage page)
	{
		if (
			PageController.Of(page)?.NavigationController is
			{ PresentingViewController: { } presenter } stack
		)
		{
			var gone = new TaskCompletionSource();
			presenter.DismissViewController(true, gone.SetResult);
			var delegated = stack.PresentationController?.Delegate as Sheet;
			if (delegated?.IsSheet == true)
			{
				SheetBackdrop.Return(stack);
			}
			await gone.Task;
			delegated?.Closed();
		}
	}
}
