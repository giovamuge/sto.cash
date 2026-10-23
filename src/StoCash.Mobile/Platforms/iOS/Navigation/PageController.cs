using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;
using Microsoft.Maui.Platform;
using UIKit;
using MauiPage = Microsoft.Maui.Controls.Page;

namespace StoCash.Mobile.Ui.Navigation;

/// <summary>
/// One MAUI page inside a native UIKit navigation stack. The page keeps its
/// own view controller, held here as a child; this controller carries what
/// UIKit reads from a stack's entries — title, large-title mode, bar items —
/// and turns UIKit's appearance callbacks into the page's Appearing and
/// Disappearing, which is where every screen loads.
///
/// This is the seam that replaced .NET MAUI's NavigationPage on iOS: under
/// iOS 26 that renderer collapses a large title and never brings it back
/// (dotnet/maui#33037). A MAUI page in a plain UINavigationController does not
/// have the defect — proven in the simulator before this was built.
/// </summary>
internal sealed class PageController : UIViewController
{
	private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<
		MauiPage,
		PageController
	> Hosts = new();

	internal PageController(MauiPage page)
	{
		Page = page;
		Hosts.AddOrUpdate(page, this);
		// Re-parented every time: the screens are singletons, and after signing
		// out and in again the window has a new root.
		page.Parent = NativeRoot.Current;
		if (page is ContentPage content)
		{
			EdgeToEdge.Apply(content);
		}
		// The bar's title only: a controller's own Title also renames the tab
		// it sits in, and Home's greeting is not the tab's name.
		NavigationItem.Title = page.Title;
		NavigationItem.LargeTitleDisplayMode = page.On<iOS>().LargeTitleDisplay() switch
		{
			LargeTitleDisplayMode.Never => UINavigationItemLargeTitleDisplayMode.Never,
			LargeTitleDisplayMode.Always => UINavigationItemLargeTitleDisplayMode.Always,
			_ => UINavigationItemLargeTitleDisplayMode.Automatic,
		};
		page.PropertyChanged += (_, args) =>
		{
			if (args.PropertyName == MauiPage.TitleProperty.PropertyName)
			{
				NavigationItem.Title = page.Title;
			}
		};
	}

	internal MauiPage Page { get; }

	/// <summary>The controller hosting a page, if it is on a native stack.</summary>
	internal static PageController? Of(MauiPage page) =>
		Hosts.TryGetValue(page, out var host) ? host : null;

	public override void ViewDidLoad()
	{
		base.ViewDidLoad();
		View!.BackgroundColor = Theme.Role.Background.ToPlatform();

		var context = NativeRoot.Current!.Handler!.MauiContext!;
		var child = Page.ToUIViewController(context);
		// A singleton screen hosted before (the previous session's tabs).
		child.RemoveFromParentViewController();
		child.View!.RemoveFromSuperview();
		AddChildViewController(child);
		child.View!.Frame = View.Bounds;
		child.View.AutoresizingMask = UIViewAutoresizing.FlexibleDimensions;
		View.AddSubview(child.View);
		child.DidMoveToParentViewController(this);
	}

	public override void ViewWillAppear(bool animated)
	{
		base.ViewWillAppear(animated);
		((IPageController)Page).SendAppearing();
	}

	/// <summary>The transition is over: a screen refreshes now, not halfway through it.</summary>
	public override void ViewDidAppear(bool animated)
	{
		base.ViewDidAppear(animated);
		(Page as Screen)?.Appeared();
	}

	public override void ViewDidDisappear(bool animated)
	{
		base.ViewDidDisappear(animated);
		((IPageController)Page).SendDisappearing();

		// Popped, or its modal closed: nothing will show it again.
		if (IsMovingFromParentViewController || NavigationController?.IsBeingDismissed == true)
		{
			Page.Handler?.DisconnectHandler();
			Hosts.Remove(Page);
		}
	}
}
