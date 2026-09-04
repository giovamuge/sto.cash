namespace StoCash.Mobile.Ui.Navigation;

/// <summary>
/// Presents a <see cref="Sheet"/> on the navigation the current page belongs
/// to, so the card is presented by the section it was opened from.
///
/// Thin on purpose: the sheet decides how it is presented (see
/// <see cref="Sheet"/>), and UIKit decides how it moves. What is left is
/// finding the right navigation and one detail MAUI does not expose.
/// </summary>
internal static class ModalHost
{
	internal static async Task PresentAsync(INavigation navigation, Sheet sheet)
	{
		await navigation.PushModalAsync(sheet, animated: true);
		ShowGrabber();
	}

	/// <summary>
	/// The grabber — the short bar at the top of a sheet — is what says the
	/// card can be dragged away, and dragging is how most people close one.
	/// UIKit does not show it by default and .NET MAUI exposes no property for
	/// it, so it is set on the presentation controller directly.
	/// </summary>
	private static void ShowGrabber()
	{
#if IOS
		if (
			UIKit
				.UIApplication.SharedApplication.ConnectedScenes.ToArray()
				.OfType<UIKit.UIWindowScene>()
				.SelectMany(scene => scene.Windows)
				.FirstOrDefault(window => window.IsKeyWindow) is
			{ RootViewController.PresentedViewController.SheetPresentationController: { } sheet }
		)
		{
			sheet.PrefersGrabberVisible = true;
		}
#endif
	}
}
