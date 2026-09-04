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
/// </summary>
internal abstract class Screen : ContentPage
{
	private bool _built;

	/// <summary>What the navigation bar shows.</summary>
	protected virtual string? Heading => null;

	protected abstract View Build();

	/// <summary>Runs each time the screen becomes visible.</summary>
	internal virtual ValueTask OnShownAsync() => ValueTask.CompletedTask;

	/// <summary>
	/// Presents a sheet on this screen's own navigation, telling it what to
	/// run once it has done its work. The callback is set here rather than
	/// left to the sheet's constructor so a screen cannot present one and
	/// forget to say what happens afterwards.
	/// </summary>
	protected Task Present(Sheet sheet, Func<Task> completed)
	{
		sheet.Completed = completed;
		return ModalHost.PresentAsync(Navigation, sheet);
	}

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
		}

		try
		{
			await OnShownAsync();
		}
		catch (Exception failure)
		{
			Console.WriteLine($"stocash: {GetType().Name} could not load: {failure}");
		}
	}
}
