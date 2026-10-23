namespace StoCash.Mobile.Ui.Navigation;

/// <summary>
/// iOS: a page whose root is a ScrollView runs edge to edge, and UIKit alone
/// insets the scroll view for the bars (ScrollStyling sets automatic insets).
/// That is the arrangement under which the large title collapses into the
/// bar and comes back — MAUI resizing the scroll view as the bar changed
/// height is what broke it. Other platforms keep MAUI's safe areas.
/// </summary>
internal static class EdgeToEdge
{
	internal static void Apply(ContentPage page)
	{
#if IOS
		if (page.Content is ScrollView scroll)
		{
			page.SafeAreaEdges = SafeAreaEdges.None;
			scroll.SafeAreaEdges = SafeAreaEdges.None;
			Automatic(scroll);
			scroll.HandlerChanged += (_, _) => scroll.Dispatcher.Dispatch(() => Automatic(scroll));
		}
#endif
	}

#if IOS
	/// <summary>
	/// After .NET MAUI's own pass, which sets an edge-to-edge scroll view's
	/// adjustment to Never — and so leaves the content behind the bars.
	/// </summary>
	private static void Automatic(ScrollView scroll)
	{
		if (scroll.Handler?.PlatformView is UIKit.UIScrollView native)
		{
			native.ContentInsetAdjustmentBehavior = UIKit
				.UIScrollViewContentInsetAdjustmentBehavior
				.Automatic;
		}
	}
#endif
}
