namespace StoCash.Mobile.Ui.Handlers;

/// <summary>
/// Every vertical scroll view bounces, even when its content fits: that is
/// how an iOS screen feels under the finger. Set once on the native view, so
/// it costs nothing per scroll.
/// </summary>
internal static class ScrollStyling
{
	internal static void Apply()
	{
#if IOS
		Microsoft.Maui.Handlers.ScrollViewHandler.Mapper.AppendToMapping(
			nameof(ScrollStyling),
			static (handler, view) =>
			{
				if (view.Orientation == ScrollOrientation.Vertical)
				{
					handler.PlatformView.AlwaysBounceVertical = true;
					// UIKit sizes the insets for the bars (EdgeToEdge).
					handler.PlatformView.ContentInsetAdjustmentBehavior = UIKit
						.UIScrollViewContentInsetAdjustmentBehavior
						.Automatic;
				}
			}
		);
#endif
	}
}
