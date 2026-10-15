using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>
/// Which bank's mail to watch. A catalog pick fills in what nobody could be
/// expected to know — the domain it writes from, the words that mark a
/// transfer — and keeps it editable behind a disclosure.
/// </summary>
internal sealed partial class ConnectScreen
{
	private CatalogBank? _picked;
	private bool _custom;

	private View BankStep()
	{
		_picked ??= _custom ? null : BankCatalog.SuggestFor(model.Account);
		var step = new VerticalStackLayout
		{
			Spacing = 24,
			Children =
			{
				Rows.Group(
					Strings.Web("connect.bank.pick"),
					null,
					[
						.. BankCatalog.All.Select(bank =>
							Choice(bank.Name, null, _picked?.Id == bank.Id, () => Pick(bank))
						),
						Choice(Strings.Web("connect.bank.other"), null, _custom, () => Pick(null)),
					]
				),
			},
		};

		if (_picked is not null || _custom)
		{
			step.Children.Add(BankForm());
		}

		return step;
	}

	private void Pick(CatalogBank? bank)
	{
		_picked = bank;
		_custom = bank is null;
		Render();
	}

	private View BankForm()
	{
		var name = Inputs.Entry("Banca Sella");
		name.Text = _picked?.Name ?? "";
		var sender = Inputs.Entry("@banca.it", email: true);
		sender.Text = _picked?.SenderPattern ?? "";
		var keywords = Inputs.Entry("bonifico, accredito");
		keywords.Text = _picked is null
			? "bonifico, accredito"
			: string.Join(", ", _picked.ContentKeywords);

		var details = Forms.Stack(
			Forms.Labelled(Strings.Web("connect.bank.sender"), Inputs.Field(sender)),
			Forms.Note(Strings.Web("connect.bank.senderHint")),
			Forms.Labelled(Strings.Web("connect.bank.keywords"), Inputs.Field(keywords)),
			Forms.Note(Strings.Web("connect.bank.keywordsHint"))
		);
		details.IsVisible = _custom;

		var reveal = Buttons.Plain(
			Strings.Web("connect.bank.details", ("sender", _picked?.SenderPattern ?? "")),
			new Command(() => { })
		);
		reveal.IsVisible = !_custom;
		reveal.Command = new Command(() =>
		{
			details.IsVisible = true;
			reveal.IsVisible = false;
		});

		var submit = Buttons.Cta(
			Strings.Web("connect.bank.submit"),
			new Command(async () =>
			{
				if (string.IsNullOrWhiteSpace(name.Text) || (sender.Text ?? "").Trim().Length < 3)
				{
					Render("connect.bank.invalid");
					return;
				}

				await DoAsync(() =>
					model.CreateSourceAsync(
						name.Text,
						sender.Text!,
						keywords.Text ?? "",
						_picked?.AmountLabel
					)
				);
			})
		);

		return Forms.Stack(
			Forms.Labelled(Strings.Web("connect.bank.name"), Inputs.Field(name)),
			reveal,
			details,
			submit
		);
	}
}
