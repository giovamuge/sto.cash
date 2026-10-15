#if IOS
using Microsoft.Maui.Platform;
using UIKit;
#endif

namespace StoCash.Mobile.Ui.Behaviors;

/// <summary>
/// Pull-to-refresh as UIKit does it: a UIRefreshControl on the screen's own
/// UIScrollView, not a RefreshView around it — the scroll view stays the
/// page's root, which the large title needs. The spinner shows only when
/// pulled and ends when the read does; refreshing on appearance stays silent.
/// </summary>
internal static class PullToRefresh
{
	internal static void Attach(ScrollView scroll, Func<Task> refresh)
	{
#if IOS
		scroll.HandlerChanged += (_, _) =>
		{
			if (
				scroll.Handler?.PlatformView is not UIScrollView native
				|| native.RefreshControl is not null
			)
			{
				return;
			}

			var control = new UIRefreshControl { TintColor = Theme.Role.Accent.ToPlatform() };
			control.ValueChanged += async (_, _) =>
			{
				try
				{
					await refresh();
				}
				finally
				{
					control.EndRefreshing();
				}
			};
			native.RefreshControl = control;
		};
#endif
	}
}
