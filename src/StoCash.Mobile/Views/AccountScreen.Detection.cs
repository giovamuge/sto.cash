using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;

namespace StoCash.Mobile.Views;

/// <summary>
/// Whether payments into this account are recognised on their own — by
/// reading the notifications its bank or service emails. Off, the row asks
/// which email the bank writes to and turns it on; with no email yet, it
/// starts connecting one for this account. On, it opens the detection's own
/// page. The bank is never a thing of its own here: it comes from the account.
/// </summary>
internal sealed partial class AccountScreen
{
	private View Detection(PayoutAccountResponse account)
	{
		var status = model.DetectionFor(account.Id);
		return Rows.Group(
			null,
			status is { } known
				? Strings.Web($"account.detection.statusHint.{BankStatuses.Key(known)}")
				: Strings.Web("payoutMethods.detection.off"),
			Rows.Row(
				Strings.Web("payoutMethods.detection.title"),
				trailing: PayoutAccountsScreen.State(status),
				tapped: () => _ = OpenDetectionAsync(account)
			)
		);
	}

	private async Task OpenDetectionAsync(PayoutAccountResponse account)
	{
		if (model.SourceFor(account) is { } watched)
		{
			var screen = source();
			screen.SourceId = watched.Id;
			screen.AccountId = account.Id;
			await Nav.PushAsync(this, Chrome.Detail(screen));
			return;
		}

		var connectEmail = Strings.Web("account.detection.connectEmail");
		var mailboxes = model.Mailboxes;
		var chosen =
			mailboxes.Count == 0
				? connectEmail
				: await DisplayActionSheetAsync(
					Strings.Web("account.detection.mailbox"),
					Strings.Web("account.detection.keep"),
					null,
					[.. mailboxes.Select(mailbox => mailbox.Address), connectEmail]
				);

		if (chosen == connectEmail)
		{
			var flow = connect();
			flow.Start(accountId: account.Id);
			await Nav.PushAsync(this, Chrome.Detail(flow));
			return;
		}

		if (
			mailboxes.FirstOrDefault(mailbox => mailbox.Address == chosen) is not { } mailbox
			|| await BankForAsync(account) is not { } bank
		)
		{
			return;
		}

		await model.EnableDetectionAsync(account.Id, mailbox.Id, bank);
		Render();
	}

	/// <summary>The bank the account says it is at, or — when it cannot tell — the owner's pick.</summary>
	private async Task<CatalogBank?> BankForAsync(PayoutAccountResponse account)
	{
		if (BankCatalog.SuggestFor(account) is { } suggested)
		{
			return suggested;
		}

		var name = await DisplayActionSheetAsync(
			Strings.Web("account.detection.bankHint"),
			Strings.Web("account.detection.keep"),
			null,
			[.. BankCatalog.All.Select(bank => bank.Name)]
		);
		return BankCatalog.All.FirstOrDefault(bank => bank.Name == name);
	}
}
