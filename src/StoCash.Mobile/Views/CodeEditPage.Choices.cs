using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>The values the code sheet asks for in a prompt or an action sheet.</summary>
internal sealed partial class CodeEditPage
{
	private async Task ChooseAccountAsync()
	{
		var names = model
			.Accounts.Select(item => item.DisplayName)
			.Prepend(Strings.Web("codes.defaultAccount"))
			.ToArray();
		var choice = await DisplayActionSheetAsync(
			Strings.Web("codes.account"),
			Strings.Web("common.cancel"),
			null,
			names
		);
		var index = Array.IndexOf(names, choice);
		if (index < 0)
		{
			return;
		}

		model.AccountId = index == 0 ? null : model.Accounts[index - 1].Id;
		Render(null);
	}

	private async Task AskAsync(string key, string initial, int max, Action<string> set)
	{
		var value = await DisplayPromptAsync(
			Strings.Web(key),
			null,
			"OK",
			Strings.Web("common.cancel"),
			initial,
			maxLength: max,
			keyboard: Keyboard.Numeric,
			initialValue: initial
		);
		if (value is null)
		{
			return;
		}

		set(value.Trim());
		Render(null);
	}
}
