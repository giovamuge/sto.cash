using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// The fields one method needs, and nothing else — for adding and for editing,
/// so there is one way to fill an IBAN in the whole app. The IBAN is checked
/// as it is typed, once it has a full IBAN's length; the handle shows the link
/// it will produce, tappable, so the owner sees their own profile before a
/// payer ever does.
/// </summary>
internal sealed class PayoutMethodSheet(PayoutMethodViewModel model) : Sheet
{
	/// <summary>Set by the presenting screen before the sheet is built.</summary>
	internal void Prepare(
		PayoutKind kind,
		string? value,
		PayoutAccountResponse? editing,
		string? ownerName
	)
	{
		model.Kind = kind;
		model.Editing = editing;
		model.Value = value ?? string.Empty;
		model.Holder = ownerName ?? string.Empty;
	}

	protected override View Build()
	{
		var error = Forms.Error();
		error.IsVisible = false;

		var fields = model.Kind == PayoutKind.Bank ? BankFields() : HandleFields();

		var name = Inputs.Entry(model.Kind == PayoutKind.Bank ? "Banca" : model.Kind.ToString());
		name.Text = model.Editing?.DisplayName ?? model.Name;
		name.TextChanged += (_, args) => model.Name = args.NewTextValue ?? "";

		var save = Buttons.Cta(
			$"{(model.Editing is null ? Strings.Web("payoutMethods.add.submit") : Strings.Web("common.save"))} →",
			new Command(async () =>
			{
				if (!model.CanSave)
				{
					return;
				}

				var failure = await model.SaveAsync();
				error.Text = failure is null ? null : Strings.Web(failure);
				error.IsVisible = failure is not null;
				if (failure is null)
				{
					await CompleteAsync();
				}
			})
		);

		return Forms.Page([
			new HorizontalStackLayout
			{
				Spacing = 12,
				Margin = new Thickness(0, 0, 0, 20),
				Children =
				{
					Marks.Method(model.Kind, 44),
					new Label
					{
						Text = Strings.Web($"payoutMethods.kind.{Key(model.Kind)}"),
						TextColor = Theme.Ink.Default,
						FontFamily = Theme.Type.SansBold,
						FontSize = 26,
						VerticalOptions = LayoutOptions.Center,
					},
				},
			},
			.. fields,
			Forms.Labelled(
				$"{Strings.Web("payoutMethods.displayName")} ({Strings.Web("common.optional")})",
				Inputs.Field(name)
			),
			error,
			save,
			Buttons.Outline(
				Strings.Web("common.cancel"),
				new Command(async () => await DismissAsync())
			),
		]);
	}

	private Forms.Field[] BankFields()
	{
		var status = new Label
		{
			FontFamily = Theme.Type.SansBold,
			FontSize = 12,
			Margin = new Thickness(0, -10, 0, 18),
		};

		var iban = Inputs.Entry("IT60 X054 2811 1010 0000 0123 456");
		iban.FontFamily = Theme.Type.Mono;
		iban.FontSize = 14;
		iban.Keyboard = Keyboard.Create(KeyboardFlags.CapitalizeCharacter);
		iban.Text = IbanText.Format(model.Editing?.Iban ?? model.Value);
		model.Value = iban.Text;
		iban.TextChanged += (_, args) =>
		{
			var formatted = IbanText.Format(args.NewTextValue ?? "");
			if (formatted != args.NewTextValue)
			{
				iban.Text = formatted;
				return;
			}

			model.Value = formatted;
			Paint(status, formatted);
		};
		Paint(status, iban.Text);

		var holder = Inputs.Entry("Mario Rossi");
		holder.Text = model.Editing?.HolderName ?? model.Holder;
		model.Holder = holder.Text ?? "";
		holder.TextChanged += (_, args) => model.Holder = args.NewTextValue ?? "";

		var bic = Inputs.Entry("BPMOIT22XXX");
		bic.Text = model.Editing?.Bic ?? "";
		bic.TextChanged += (_, args) => model.Bic = args.NewTextValue ?? "";
		var bicField = Inputs.Field(bic);
		bicField.IsVisible = !string.IsNullOrEmpty(bic.Text);

		var reveal = new Button
		{
			Text = Strings.Web("payoutMethods.bicToggle"),
			BackgroundColor = Colors.Transparent,
			TextColor = Theme.Ink.I700,
			BorderWidth = 0,
			FontFamily = Theme.Type.SansBold,
			FontSize = 12,
			HorizontalOptions = LayoutOptions.Start,
			Padding = 0,
			Margin = new Thickness(0, 0, 0, 12),
			IsVisible = !bicField.IsVisible,
		};
		reveal.Clicked += (_, _) =>
		{
			bicField.IsVisible = true;
			reveal.IsVisible = false;
		};

		return
		[
			Forms.Labelled(Strings.Web("payoutMethods.iban"), Inputs.Field(iban)),
			status,
			Forms.Labelled(Strings.Web("payoutMethods.holderName"), Inputs.Field(holder)),
			reveal,
			bicField,
		];
	}

	/// <summary>
	/// The verdict waits until the input has a full IBAN's shape: telling
	/// someone "invalid" at the third character is noise.
	/// </summary>
	private static void Paint(Label status, string iban)
	{
		if (IbanText.IsValid(iban))
		{
			status.TextColor = Theme.Moss;
			status.Text =
				$"✓ {BankDirectory.FromIban(iban)?.Name ?? Strings.Web("payoutMethods.ibanValid")}";
		}
		else if (IbanText.LooksLikeIban(iban))
		{
			status.TextColor = Theme.Ember600;
			status.Text = Strings.Web("payoutMethods.ibanWrongDigits");
		}
		else
		{
			status.TextColor = Theme.Ink.I600;
			status.Text = Strings.Web("payoutMethods.ibanHint");
		}
	}

	private Forms.Field[] HandleFields()
	{
		var key = Key(model.Kind);
		var preview = new Label
		{
			TextColor = Theme.Moss,
			FontFamily = Theme.Type.MonoBold,
			FontSize = 12,
			Margin = new Thickness(0, -10, 0, 18),
		};
		preview.GestureRecognizers.Add(
			new TapGestureRecognizer
			{
				Command = new Command(async () =>
				{
					if (PayoutInput.HandleFrom(model.Value) is { Length: > 0 } handle)
					{
						await Launcher.Default.OpenAsync(PaymentLinks.For(model.Kind, handle));
					}
				}),
			}
		);

		var entry = Inputs.Entry(
			Strings.Web($"payoutMethods.{key}Placeholder"),
			keyboard: Keyboard.Url
		);
		entry.Text = model.Editing is { } account ? PayoutKinds.HandleOf(account) : model.Value;
		model.Value = entry.Text ?? "";
		entry.TextChanged += (_, args) =>
		{
			model.Value = args.NewTextValue ?? "";
			Preview(preview);
		};
		Preview(preview);

		return
		[
			Forms.Labelled(Strings.Web($"payoutMethods.{key}Handle"), Inputs.Field(entry)),
			preview,
			Forms.Note(Strings.Web($"payoutMethods.{key}HandleHint")),
		];
	}

	private void Preview(Label preview)
	{
		var handle = PayoutInput.HandleFrom(model.Value);
		preview.Text =
			handle.Length > 0
				? $"✓ {PaymentLinks.Display(PaymentLinks.For(model.Kind, handle))} ↗"
				: null;
	}

	internal static string Key(PayoutKind kind) =>
		kind switch
		{
			PayoutKind.PayPal => "paypal",
			PayoutKind.Revolut => "revolut",
			PayoutKind.Satispay => "satispay",
			_ => "iban",
		};
}
