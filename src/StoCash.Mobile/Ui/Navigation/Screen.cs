namespace StoCash.Mobile.Ui.Navigation;

/// <summary>
/// One destination — a real <see cref="ContentPage"/>, so the platform's own
/// navigation controller owns it.
///
/// This used to be a plain object rendered into a custom host. That host was a
/// reimplementation of UINavigationController: it drew a bar, faded a title
/// against scroll offset, and tracked its own stack. Everything it did, UIKit
/// already does — and the things it could not do, like the interactive
/// swipe-back gesture, are the ones people notice.
///
/// The view is still built lazily on first appearance rather than in the
/// constructor: a tab's page is constructed when the tab bar is, and building
/// four screens' worth of tree at launch is what TabbedPage is criticised for.
/// Deferring it to first appearance is what removes that cost.
///
/// The first load arrives in one piece. Until it is in, the content is
/// hidden — the large title is already there — so no half-filled page and
/// no empty state ("no accounts yet") shows before the data that would
/// contradict it; past a quarter of a second the system spinner says it is
/// loading. Then everything fades in at once. Later visits keep what is on
/// screen and refresh it in place.
/// </summary>
internal abstract partial class Screen : ContentPage
{
	/// <summary>How long a first load may take before the spinner shows — less flickers.</summary>
	private static readonly TimeSpan SpinnerDelay = TimeSpan.FromMilliseconds(250);

	private bool _built;
	private bool _loading;
	private bool _loaded;

	/// <summary>What the navigation bar shows.</summary>
	protected virtual string? Heading => null;

	protected abstract View Build();

	/// <summary>Runs each time the screen becomes visible.</summary>
	internal virtual ValueTask OnShownAsync() => ValueTask.CompletedTask;

	/// <summary>
	/// async void because it overrides a lifecycle callback, which is the one
	/// case the guidance allows it — and precisely because an exception in an
	/// async void is unobserved, it is caught here rather than left to take
	/// the process down from a background thread.
	/// </summary>
	protected override async void OnAppearing()
	{
		base.OnAppearing();

		if (!_built)
		{
			_built = true;
			Title = Heading ?? string.Empty;
			BackgroundColor = Theme.Paper.P100;
			Content = Build();
			EdgeToEdge.Apply(this);
		}

		if (_loaded)
		{
#if !IOS
			// No end-of-transition signal here; iOS refreshes in Appeared.
			await ShowAsync();
#endif
			return;
		}

		if (_loading)
		{
			// Shown again before the first load finished: that load reveals it.
			return;
		}

		_loading = true;
		Content.Opacity = 0;
		using var spinner = new CancellationTokenSource();
		_ = SpinAfterDelayAsync(spinner.Token);
		await ShowAsync();
		spinner.Cancel();
		_loaded = true;
		LoadingIndicator.Hide(this);
		await Reveal(Content);
#if DEBUG
		await DebugScrollAsync();
#endif
	}

	/// <summary>
	/// iOS: the screen is fully on screen, its transition finished. A loaded
	/// screen re-reads from here, so a redraw — if the data changed at all —
	/// never competes with the tab's crossfade or a push for the main thread.
	/// The first load still starts at Appearing: there is nothing on screen
	/// to disturb yet, and every millisecond earlier shows.
	/// </summary>
	internal void Appeared()
	{
		if (_loaded)
		{
			_ = ShowAsync();
		}
	}

	private async Task ShowAsync()
	{
		try
		{
			await OnShownAsync();
		}
		catch (Exception failure)
		{
			Console.WriteLine($"stocash: {GetType().Name} could not load: {failure}");
		}
	}

	private async Task SpinAfterDelayAsync(CancellationToken loaded)
	{
		try
		{
			await Task.Delay(SpinnerDelay, loaded);
			// The delay can end in the same turn the load does: its continuation
			// is then already queued when the cancellation comes.
			if (!_loaded)
			{
				LoadingIndicator.Show(this);
			}
		}
		catch (OperationCanceledException)
		{
			// Loaded in time: no spinner at all.
		}
	}

	/// <summary>A short fade, or none when the person asked for less motion.</summary>
	private static Task Reveal(View content) =>
		LoadingIndicator.ReduceMotion
			? SetOpaque(content)
			: content.FadeToAsync(1, 180, Easing.CubicOut);

	private static Task SetOpaque(View content)
	{
		content.Opacity = 1;
		return Task.CompletedTask;
	}
}
