using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using DatePicker = Microsoft.Maui.Controls.DatePicker;

namespace StoCash.Mobile.Views;

/// <summary>The parts of the code sheet: its link, its price, and its limits.</summary>
internal sealed partial class CodeEditPage
{
	private static View LinkGroup(string link, int issued) =>
		Rows.Group(
			Strings.Web("codes.linkTitle"),
			Strings.Web("codes.prefillHint"),
			Rows.Value(
				Strings.Web("codes.issued", ("count", issued)),
				link,
				async () =>
				{
					await Clipboard.Default.SetTextAsync(link);
					await Feedback.CopiedAsync();
				},
				mono: true
			)
		);

	private View PriceFields()
	{
		var code = Text(model.Code, "CORSO25", 20, value => model.Code = value);
		code.FontFamily = Theme.Type.MonoBold;
		code.Keyboard = Keyboard.Create(KeyboardFlags.CapitalizeCharacter);
		var amount = Text(model.Amount, "25,00", 12, value => model.Amount = value);
		amount.Keyboard = Keyboard.Numeric;

		return Forms.Stack(
			Forms.Labelled(Strings.Web("codes.code"), Inputs.Field(code)),
			Forms.Note(Strings.Web("codes.codeHint")),
			Forms.Labelled(
				Strings.Web("codes.titleField"),
				Inputs.Field(Text(model.Title, "", 140, value => model.Title = value))
			),
			Forms.Labelled(Strings.Web("codes.amount"), Inputs.Field(amount)),
			Forms.Labelled(
				Strings.Web("codes.currency"),
				Inputs.Field(Text(model.Currency, "EUR", 3, value => model.Currency = value))
			)
		);
	}

	/// <summary>Where the money goes, and when the link stops taking payments.</summary>
	private View LimitRows()
	{
		var account = model.Accounts.FirstOrDefault(item => item.Id == model.AccountId);
		var date = new DatePicker
		{
			MinimumDate = DateTime.Today,
			Date = model.ValidUntil ?? DateTime.Today.AddDays(30),
			TextColor = Theme.Role.Accent,
			FontFamily = Theme.Type.Sans,
			FontSize = Theme.TextSize.Body,
		};
		date.DateSelected += (_, args) => model.ValidUntil = args.NewDate;

		return Rows.Group(
			null,
			Strings.Web("codes.maxPaymentsHint"),
			Rows.Choice(
				Strings.Web("codes.account"),
				account?.DisplayName ?? Strings.Web("codes.defaultAccount"),
				() => _ = ChooseAccountAsync()
			),
			Rows.Choice(
				Strings.Web("codes.maxQuantity"),
				model.MaxQuantity,
				() => _ = AskAsync("codes.maxQuantity", "1", 2, v => model.MaxQuantity = v)
			),
			Rows.Choice(
				Strings.Web("codes.maxPayments"),
				model.MaxPayments.Length > 0 ? model.MaxPayments : "∞",
				() => _ = AskAsync("codes.maxPayments", "", 6, v => model.MaxPayments = v)
			),
			Rows.Toggle(
				Strings.Web("codes.validUntil"),
				model.ValidUntil is not null,
				on =>
				{
					model.ValidUntil = on ? DateTime.Today.AddDays(30) : null;
					Render(null);
				}
			),
			model.ValidUntil is null ? null : Rows.Field(date),
			model.Editing is null
				? null
				: Rows.Toggle(
					Strings.Web("codes.active"),
					model.IsActive,
					on => model.IsActive = on
				)
		);
	}

	private static Entry Text(string value, string placeholder, int max, Action<string> changed)
	{
		var entry = Inputs.Entry(placeholder);
		entry.Text = value;
		entry.MaxLength = max;
		entry.TextChanged += (_, args) => changed(args.NewTextValue ?? "");
		return entry;
	}
}
