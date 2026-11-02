using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;

namespace StoCash.Mobile.Views;

/// <summary>
/// Which banks write to this email — several at once, so the one filter that
/// follows carries all of them. Only the catalog: what each bank sends from is
/// ours to know, and a bank that is missing is reported rather than typed in.
/// A bank already on the email is shown, fixed, so adding one later does not
/// read as starting over.
/// </summary>
internal sealed partial class ConnectScreen
{
	private readonly HashSet<string> _chosen = [];

	private View BanksStep()
	{
		var linked = model
			.Sources.Select(source => source.SenderPattern)
			.ToHashSet(StringComparer.OrdinalIgnoreCase);
		if (_chosen.Count == 0 && BankCatalog.SuggestFor(model.Account) is { } suggested)
		{
			_chosen.Add(suggested.Id);
		}

		var rows = BankCatalog
			.All.Select(bank =>
				linked.Contains(bank.SenderPattern)
					? Rows.Row(bank.Name, Strings.Web("connect.banks.already"))
					: Rows.Toggle(
						bank.Name,
						_chosen.Contains(bank.Id),
						on =>
						{
							if (on)
							{
								_chosen.Add(bank.Id);
							}
							else
							{
								_chosen.Remove(bank.Id);
							}
						}
					)
			)
			.ToArray();

		return new VerticalStackLayout
		{
			Spacing = 24,
			Children =
			{
				Rows.Group(
					Strings.Web("connect.banks.pick"),
					Strings.Web("connect.banks.missing"),
					rows
				),
				Buttons.Cta(
					Strings.Web("connect.banks.submit"),
					new Command(async () =>
					{
						var banks = BankCatalog
							.All.Where(bank => _chosen.Contains(bank.Id))
							.ToList();
						if (banks.Count == 0)
						{
							Render("connect.banks.none");
							return;
						}

						var proven =
							model.Mailbox?.State
							is Domain.Notifications.EmailConnectionState.Connected;
						var failure = await model.AddBanksAsync(banks);
						if (failure is not null)
						{
							Render(failure);
							return;
						}

						_chosen.Clear();
						// On a proven email there is nothing left to prove: back to
						// it, where the new bank's own filter is one tap away.
						if (proven)
						{
							await Nav.PopAsync(this);
							return;
						}
						await ReloadAsync();
					})
				),
			},
		};
	}
}
