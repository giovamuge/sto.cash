using UIKit;

namespace StoCash.Mobile.Ui.Navigation;

/// <summary>
/// The window's page on iOS: an empty MAUI page whose controller holds the
/// native tab bar or stack as a child. Every hosted page is parented to it,
/// so pages still find their window — for alerts, action sheets, the
/// dispatcher — without being inside a MAUI navigation container.
/// </summary>
internal sealed class NativeRoot : ContentPage
{
	private readonly Func<UIViewController> _build;
	private UIViewController? _child;

	internal NativeRoot(Func<UIViewController> build)
	{
		_build = build;
		BackgroundColor = Theme.Role.Background;
		Current = this;
		HandlerChanged += (_, _) => Attach();
	}

	/// <summary>The root currently in the window; pages are parented to it.</summary>
	internal static NativeRoot? Current { get; private set; }

	/// <summary>The native controller this root holds — tabs or a stack.</summary>
	internal UIViewController? Child => _child;

	/// <summary>Raised once the native controller is in place.</summary>
	internal event Action<UIViewController>? Attached;

	/// <summary>The page on top of the visible stack, if any.</summary>
	internal Page? TopPage
	{
		get
		{
			var stack =
				_child as UINavigationController
				?? (_child as UITabBarController)?.SelectedViewController as UINavigationController;
			return (stack?.TopViewController as PageController)?.Page;
		}
	}

	private void Attach()
	{
		if (_child is not null || Handler is not IPlatformViewHandler { ViewController: { } host })
		{
			return;
		}

		Current = this;
		_child = _build();
		host.AddChildViewController(_child);
		_child.View!.Frame = host.View!.Bounds;
		_child.View.AutoresizingMask = UIViewAutoresizing.FlexibleDimensions;
		host.View.AddSubview(_child.View);
		_child.DidMoveToParentViewController(host);
		Attached?.Invoke(_child);
	}
}
