using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>The fields of each kind: an IBAN checked as it is typed, or a handle with its link.</summary>
internal sealed partial class PayoutMethodPage
{
	private Forms.Field[] BankFields()
	{
		var status = new Label
		{
			FontFamily = Theme.Type.SansBold,
			FontSize = Theme.TextSize.Footnote,
		};

		var iban = Inputs.Entry("IT60 X054 2811 1010 0000 0123 456");
		iban.FontFamily = Theme.Type.Mono;
		iban.FontSize = Theme.TextSize.Subhead;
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

		var reveal = Buttons.Plain(Strings.Web("payoutMethods.bicToggle"), new Command(() => { }));
		reveal.IsVisible = !bicField.IsVisible;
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
			status.TextColor = Theme.Role.Success;
			status.Text =
				$"✓ {BankDirectory.FromIban(iban)?.Name ?? Strings.Web("payoutMethods.ibanValid")}";
		}
		else if (IbanText.LooksLikeIban(iban))
		{
			status.TextColor = Theme.Role.Danger;
			status.Text = Strings.Web("payoutMethods.ibanWrongDigits");
		}
		else
		{
			status.TextColor = Theme.Role.Secondary;
			status.Text = Strings.Web("payoutMethods.ibanHint");
		}
	}

	private Forms.Field[] HandleFields()
	{
		var key = Key(model.Kind);
		var preview = new Label
		{
			TextColor = Theme.Role.Success,
			FontFamily = Theme.Type.MonoBold,
			FontSize = Theme.TextSize.Footnote,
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
}
