#if DEBUG && IOS
using UIKit;

namespace StoCash.Mobile;

/// <summary>
/// Development only: does the system's page sheet push the screen behind it
/// back on this iOS version? A separate window holding nothing but UIKit
/// presents one (route "uikit-sheet"); no MAUI and no SheetBackdrop involved.
/// </summary>
internal static class SheetProbe
{
	private static UIWindow? _window;

	internal static void Show()
	{
		var scene = UIApplication.SharedApplication.ConnectedScenes.OfType<UIWindowScene>().First();
		var variant = Environment.GetEnvironmentVariable("STOCASH_PROBE_VARIANT") ?? "";
		var content = new UIViewController { Title = "Behind" };
		content.View!.BackgroundColor = UIColor.SystemRed;
		UIViewController root = variant == "nav" ? new UINavigationController(content) : content;
		_window = new UIWindow(scene) { RootViewController = root };
		_window.MakeKeyAndVisible();

		var sheet = new UIViewController
		{
			ModalPresentationStyle = UIModalPresentationStyle.PageSheet,
		};
		sheet.View!.BackgroundColor = UIColor.SystemBackground;
		if (variant == "detents" && sheet.SheetPresentationController is { } controller)
		{
			controller.Detents =
			[
				UISheetPresentationControllerDetent.CreateMediumDetent(),
				UISheetPresentationControllerDetent.CreateLargeDetent(),
			];
			controller.SelectedDetentIdentifier =
				UISheetPresentationControllerDetentIdentifier.Large;
			controller.PrefersGrabberVisible = true;
		}
		root.BeginInvokeOnMainThread(async () =>
		{
			await Task.Delay(800);
			await root.PresentViewControllerAsync(sheet, true);
		});
	}
}
#endif
