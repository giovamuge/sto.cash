#if IOS
using UIKit;
#endif

namespace StoCash.Mobile.Ui.Navigation;

/// <summary>
/// The system's own spinner, centred on a screen whose first load is slow.
/// On iOS it is a UIActivityIndicatorView laid over the page's native view
/// rather than a MAUI view beside the content: the ScrollView has to stay
/// the page's root for UIKit to track it under the large title, so nothing
/// may be wrapped around it. Elsewhere the content's fade-in is the signal.
/// </summary>
internal static class LoadingIndicator
{
#if IOS
	private const nint Tag = 0x5743;

	/// <summary>Whether Reduce Motion is on: fades become cuts.</summary>
	internal static bool ReduceMotion => UIAccessibility.IsReduceMotionEnabled;

	internal static void Show(ContentPage page)
	{
		if (page.Handler?.PlatformView is not UIView host || host.ViewWithTag(Tag) is not null)
		{
			return;
		}

		var spinner = new UIActivityIndicatorView(UIActivityIndicatorViewStyle.Large)
		{
			Tag = Tag,
			Color = UIColor.SecondaryLabel,
			TranslatesAutoresizingMaskIntoConstraints = false,
		};
		host.AddSubview(spinner);
		NSLayoutConstraint.ActivateConstraints([
			spinner.CenterXAnchor.ConstraintEqualTo(host.CenterXAnchor),
			spinner.CenterYAnchor.ConstraintEqualTo(host.CenterYAnchor),
		]);
		spinner.StartAnimating();
	}

	internal static void Hide(ContentPage page)
	{
		if (page.Handler?.PlatformView is UIView host && host.ViewWithTag(Tag) is { } spinner)
		{
			spinner.RemoveFromSuperview();
		}
	}
#else
	internal static bool ReduceMotion => false;

	internal static void Show(ContentPage page) { }

	internal static void Hide(ContentPage page) { }
#endif
}
