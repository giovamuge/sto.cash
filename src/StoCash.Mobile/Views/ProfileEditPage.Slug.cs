using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>Whether a link name is free, asked a moment after typing stops.</summary>
internal sealed partial class ProfileEditPage
{
	private async Task CheckAsync(string slug, Label status)
	{
		_check?.Cancel();
		var mine = _check = new CancellationTokenSource();
		status.TextColor = Theme.Role.Secondary;
		status.Text = Strings.Web("link.slugStatus.checking");

		try
		{
			await Task.Delay(350, mine.Token);
		}
		catch (TaskCanceledException)
		{
			return;
		}

		var verdict = await model.CheckAsync(slug);
		if (mine.IsCancellationRequested)
		{
			return;
		}

		status.Text = Strings.Web($"link.slugStatus.{verdict}");
		status.TextColor =
			verdict is "available" or "current" ? Theme.Role.Success
			: verdict is "taken" or "invalid" ? Theme.Role.Danger
			: Theme.Role.Secondary;
	}
}
