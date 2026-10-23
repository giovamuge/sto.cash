namespace StoCash.Mobile.Ui.Navigation;

internal abstract partial class Screen
{
#if DEBUG
	/// <summary>
	/// Development only: STOCASH_DEBUG_SCROLL scrolls the screen by that many
	/// points once it has loaded, so the large title's collapse can be checked
	/// in a screenshot without dragging.
	/// </summary>
	private async Task DebugScrollAsync()
	{
		// A comma-separated list scrolls to each offset in turn: "300,0" goes
		// down and back up, which is what the large title has to survive.
		if (Environment.GetEnvironmentVariable("STOCASH_DEBUG_SCROLL") is not { Length: > 0 } steps)
		{
			return;
		}

		foreach (var step in steps.Split(','))
		{
			await Task.Delay(1200);
			var end = step == "end";
			if ((end || int.TryParse(step, out _)) && Find(Content) is { } scroll)
			{
				var y = end
					? 0
					: int.Parse(step, System.Globalization.CultureInfo.InvariantCulture);
#if IOS
				// Natively, measured from the true top — above zero when a large
				// title is out — as a finger would move it. "end" is the real
				// bottom of the content, wherever that is by now.
				if (scroll.Handler?.PlatformView is UIKit.UIScrollView native)
				{
					var target = end
						? native.ContentSize.Height
							- native.Bounds.Height
							+ native.AdjustedContentInset.Bottom
						: y - native.AdjustedContentInset.Top;
					native.SetContentOffset(new CoreGraphics.CGPoint(0, target), true);
					continue;
				}
#endif
				await scroll.ScrollToAsync(0, y, animated: true);
			}
		}
	}

	private static ScrollView? Find(IView? view) =>
		view switch
		{
			ScrollView scroll => scroll,
			RefreshView refresh => Find(refresh.Content),
			Layout layout => layout
				.Children.Select(Find)
				.FirstOrDefault(found => found is not null),
			_ => null,
		};
#endif
}
