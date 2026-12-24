using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Services;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

// Connecting an account at its bank, and ending the connection.
internal sealed partial class AccountScreen
{
	private async Task ConnectBankAsync(string iban)
	{
		if (_banks is not { Count: > 0 } banks)
		{
			return;
		}

		var chosen = await DisplayActionSheetAsync(
			Strings.Web("account.bankFeed.bank"),
			Strings.Web("account.bankFeed.keep"),
			null,
			[.. banks.Select(bank => bank.Name)]
		);
		if (banks.FirstOrDefault(bank => bank.Name == chosen) is not { } bank)
		{
			return;
		}

		string? outcome;
		try
		{
			var start = await model.Api.AuthorizeBankAsync(
				new BankAuthorizeRequest(bank.Name, iban[..2], BankConsent.ReturnPath)
			);
			outcome = await bankConsent.RequestAsync(new Uri(start.Url));
		}
		catch (ApiException failure) when (failure.IsPlanLimit)
		{
			outcome = "planLimit";
		}
		catch (Exception)
		{
			outcome = "rejected";
		}

		if (outcome is not null && outcome != "connected")
		{
			await DisplayAlertAsync(
				Strings.Web("account.bankFeed.title"),
				Strings.Web(
					outcome == "planLimit"
						? "common.planLimit"
						: $"account.bankFeed.outcome.{outcome}"
				),
				"OK"
			);
		}

		await OnShownAsync();
	}

	private async Task DisconnectBankAsync(BankConnectionResponse connection)
	{
		var disconnect = Strings.Web("account.bankFeed.disconnect");
		var choice = await DisplayActionSheetAsync(
			Strings.Web("account.bankFeed.disconnectConfirm"),
			Strings.Web("account.bankFeed.keep"),
			disconnect
		);
		if (choice != disconnect)
		{
			return;
		}

		await model.Api.DisconnectBankAsync(connection.Id);
		await OnShownAsync();
	}
}
