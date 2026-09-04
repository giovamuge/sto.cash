using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;

namespace StoCash.Mobile.Ui.Navigation;

/// <summary>
/// A modally-presented page.
///
/// The presentation style is declared here, in the page's own constructor,
/// rather than by whoever pushes it. That is the arrangement the trenini-app
/// uses, and it is the safer one: the style is a property of what the page
/// *is*, so it is set long before .NET MAUI builds the wrapper controller that
/// reads it, and it cannot be forgotten at one of several call sites.
///
/// PageSheet is what gives the card its depth — the presenting screen scales
/// back and dims behind it, and it can be dragged away. That is UIKit's own
/// transition; nothing here animates anything.
/// </summary>
internal abstract class Sheet : ContentPage
{
	private bool _built;

	protected Sheet()
	{
		BackgroundColor = Theme.Paper.P100;
		On<iOS>().SetModalPresentationStyle(UIModalPresentationStyle.PageSheet);
	}

	/// <summary>
	/// Run after the sheet has done its work, before it closes — how the list
	/// underneath learns it has something new to show.
	/// </summary>
	internal Func<Task>? Completed { get; set; }

	protected abstract View Build();

	/// <summary>
	/// Built on first appearance, like <see cref="Screen"/>: a sheet resolved
	/// from the container should cost nothing until it is actually presented.
	/// </summary>
	protected override void OnAppearing()
	{
		base.OnAppearing();

		if (_built)
		{
			return;
		}

		_built = true;
		Content = Build();
	}

	/// <summary>Reports the work done, then dismisses.</summary>
	protected async Task CompleteAsync()
	{
		if (Completed is { } completed)
		{
			await completed();
		}

		await DismissAsync();
	}

	protected Task DismissAsync() =>
		Navigation.ModalStack.Count > 0
			? Navigation.PopModalAsync(animated: true)
			: Task.CompletedTask;
}
