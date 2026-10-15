using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>
/// Where the money goes, asked only when there is more than one account, and
/// the payer's IBAN — rarely known, so one row with its value rather than a
/// field always on screen.
/// </summary>
internal sealed partial class RequestDetailsPage
{
	private View Where()
	{
		var account = model.Accounts.FirstOrDefault(item => item.Id == model.AccountId);
		var iban = model.ExpectedIban.Trim();
		return Rows.Group(
			null,
			null,
			model.Accounts.Count > 1 && account is not null
				? Rows.Choice(
					Strings.Web("request.receiveRow"),
					account.DisplayName,
					() => _ = ChooseAccountAsync()
				)
				: null,
			Rows.Choice(
				Typography.Sentence(Strings.Web("request.expectedIban")),
				iban.Length > 0 ? $"•••• {iban[^4..]}" : Strings.Web("request.none"),
				() => _ = AskIbanAsync()
			)
		);
	}

	private async Task ChooseAccountAsync()
	{
		var names = model.Accounts.Select(item => item.DisplayName).ToArray();
		var choice = await DisplayActionSheetAsync(
			Strings.Web("request.receiveRow"),
			Strings.Web("common.cancel"),
			null,
			names
		);
		var index = Array.IndexOf(names, choice);
		if (index < 0)
		{
			return;
		}

		model.AccountId = model.Accounts[index].Id;
		Render();
	}

	private async Task AskIbanAsync()
	{
		var iban = await DisplayPromptAsync(
			Typography.Sentence(Strings.Web("request.expectedIban")),
			Strings.Web("request.ibanPrompt"),
			"OK",
			Strings.Web("common.cancel"),
			"IT60X0542811101000000123456",
			maxLength: 34,
			keyboard: Keyboard.Create(KeyboardFlags.CapitalizeCharacter),
			initialValue: model.ExpectedIban
		);
		if (iban is null)
		{
			return;
		}

		model.ExpectedIban = iban.Replace(" ", "", StringComparison.Ordinal);
		Render();
	}
}
