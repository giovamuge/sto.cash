using CoreAnimation;
using CoreGraphics;
using Microsoft.Maui.Platform;
using UIKit;

namespace StoCash.Mobile.Ui.Navigation;

/// <summary>
/// The screen behind a sheet steps back: it shrinks, rounds its corners and
/// leaves black around it, the way iOS presented sheets up to iOS 18. iOS 26
/// no longer does this for a page sheet — checked with a window holding
/// nothing but UIKit — so it is drawn here.
///
/// Every change rides UIKit's own transition coordinator, so it moves with
/// the sheet frame for frame, follows a finger dragging the sheet down, and
/// reverses by itself if the drag is let go. The window's root view is only
/// transformed — no snapshot, no extra view, no layout pass.
/// </summary>
internal static class SheetBackdrop
{
	private const float Scale = 0.92f;
	private const float Radius = 12;

	/// <summary>Call right after asking UIKit to present the sheet.</summary>
	internal static void Recede(UIViewController sheet)
	{
		if (Backdrop() is not { } view)
		{
			return;
		}

		if (view.Window is { } window)
		{
			window.BackgroundColor = UIColor.Black;
		}
		view.Layer.CornerCurve = CACornerCurve.Continuous;
		view.ClipsToBounds = true;
		Animate(sheet, () => Back(view), () => Front(view));
	}

	/// <summary>Call as the sheet starts closing, by Cancel, Done or a swipe.</summary>
	internal static void Return(UIViewController sheet)
	{
		if (Backdrop() is { } view)
		{
			Animate(sheet, () => Front(view), () => Back(view));
		}
	}

	private static void Animate(UIViewController sheet, Action change, Action undo)
	{
		if (sheet.GetTransitionCoordinator() is not { } coordinator)
		{
			change();
			return;
		}

		coordinator.AnimateAlongsideTransition(
			_ => change(),
			context =>
			{
				if (context.IsCancelled)
				{
					undo();
				}
			}
		);
	}

	private static void Back(UIView view)
	{
		view.Transform = CGAffineTransform.MakeScale(Scale, Scale);
		view.Layer.CornerRadius = Radius / Scale;
	}

	private static void Front(UIView view)
	{
		view.Transform = CGAffineTransform.MakeIdentity();
		view.Layer.CornerRadius = 0;
	}

	/// <summary>The window's root view: what the user sees behind the sheet.</summary>
	private static UIView? Backdrop() =>
		NativeRoot.Current?.Handler is IPlatformViewHandler { ViewController.View: { } view }
			? view
			: null;
}
