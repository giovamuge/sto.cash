using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;
using UIKit;
using MauiPage = Microsoft.Maui.Controls.Page;
using MauiStyle = Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific.UIModalPresentationStyle;
using UIModalPresentationStyle = UIKit.UIModalPresentationStyle;

namespace StoCash.Mobile.Ui.Navigation;

/// <summary>The sheet's delegate and its stack.</summary>
internal static partial class NativeModal
{
	/// <summary>Guards the swipe, and reports the close to the page underneath.</summary>
	private sealed class Sheet(
		ContentPage page,
		Func<bool>? hasChanges,
		MauiPage? below,
		bool isSheet
	) : UIAdaptivePresentationControllerDelegate
	{
		private bool _closed;

		internal bool IsSheet => isSheet;

		/// <summary>A swipe has started closing it: the screen behind follows the finger.</summary>
		public override void WillDismiss(UIPresentationController presentationController)
		{
			if (isSheet)
			{
				SheetBackdrop.Return(presentationController.PresentedViewController);
			}
		}

		public override bool ShouldDismiss(UIPresentationController presentationController) =>
			hasChanges?.Invoke() != true;

		public override void DidAttemptToDismiss(UIPresentationController presentationController) =>
			_ = ModalBar.CancelAsync(page, hasChanges);

		public override void DidDismiss(UIPresentationController presentationController) =>
			Closed();

		internal void Closed()
		{
			if (_closed)
			{
				return;
			}

			_closed = true;
			if (below is not null)
			{
				((IPageController)below).SendAppearing();
				// The sheet is gone, so this is also the end of the transition.
				(below as Screen)?.Appeared();
			}
		}
	}

	/// <summary>
	/// The modal's stack. As a sheet it takes over the status bar, light over
	/// the black the receding screen leaves around it.
	/// </summary>
	private sealed class SheetStack(UIViewController root) : UINavigationController(root)
	{
		public override UIStatusBarStyle PreferredStatusBarStyle() =>
			ModalPresentationCapturesStatusBarAppearance
				? UIStatusBarStyle.LightContent
				: base.PreferredStatusBarStyle();
	}
}
