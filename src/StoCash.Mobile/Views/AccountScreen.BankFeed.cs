using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Services;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>
/// "Account transactions", as on the console's account page: the account's
/// incoming transfers read at the bank with the owner's consent (PSD2,
/// read-only). Shown only for an IBAN, and only where the server has a bank
/// feed or the account is already connected. The consent runs on the bank's
/// own screen in the system's authentication session.
/// </summary>
internal sealed partial class AccountScreen
{
	private IReadOnlyList<BankConnectionResponse> _bankConnections = [];

	/// <summary>Null when the server has no bank feed.</summary>
	private IReadOnlyList<BankInstitutionResponse>? _banks;

	private async Task ReadBankFeedAsync(PayoutAccountResponse? account)
	{
		if (account?.Iban is not { Length: >= 2 } iban)
		{
			return;
		}

		try
		{
			var connections = model.Api.ListBankConnectionsAsync();
			_banks = await model.Api.ListBankInstitutionsAsync(iban[..2].ToUpperInvariant());
			_bankConnections = await connections;
		}
		catch (Exception)
		{
			// The block is an extra: a failure leaves it out rather than the page.
			_banks = null;
			_bankConnections = [];
		}
	}

	private View? BankFeed(PayoutAccountResponse account)
	{
		var iban = account.Iban?.Replace(" ", "", StringComparison.Ordinal).ToUpperInvariant();
		if (iban is null)
		{
			return null;
		}

		var connection = _bankConnections.FirstOrDefault(candidate => candidate.Iban == iban);
		if (_banks is null && connection is null)
		{
			return null;
		}

		var connected = connection is { Connected: true };
		var footer =
			connected
				? Strings.Web(
					"account.bankFeed.validUntil",
					("date", Money.DateTime(connection!.ValidUntil))
				)
			: connection?.DisconnectReason is { } reason
				? Strings.Web($"account.bankFeed.ended.{reason}")
			: Strings.Web("account.bankFeed.lead");

		return Rows.Group(
			null,
			footer,
			Rows.Row(
				Strings.Web("account.bankFeed.title"),
				connected ? connection!.Institution : null,
				trailing: Pills.Badge(
					Strings.Web(
						connected ? "account.bankFeed.outcome.connected" : "account.bankFeed.off"
					),
					connected ? Theme.Role.Success : Theme.Role.Tertiary
				),
				tapped: () =>
					_ = (connected ? DisconnectBankAsync(connection!) : ConnectBankAsync(iban))
			)
		);
	}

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
