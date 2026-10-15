using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;
using Page = Microsoft.Maui.Controls.Page;

namespace StoCash.Mobile.Views;

/// <summary>
/// The fields one method needs, and nothing else — for adding and for editing,
/// so there is one way to fill an IBAN in the whole app. The IBAN is checked
/// as it is typed, once it has a full IBAN's length; the handle shows the link
/// it will produce, tappable, so the owner sees their own profile before a
/// payer ever does.
///
/// Opened modally with the platform's default presentation. The screen
/// underneath reloads its list when it reappears, so nothing is handed back.
/// </summary>
internal sealed partial class PayoutMethodPage : ContentPage
{
	private readonly PayoutMethodViewModel model;
	private (string Value, string Holder, string Name) _initial;

	public PayoutMethodPage(PayoutMethodViewModel model)
	{
		// A sheet, declared by the page itself — honoured by the native
		// presentation on iOS (NativeModal), ignored elsewhere.
		On<iOS>().SetModalPresentationStyle(UIModalPresentationStyle.PageSheet);
		this.model = model;
		BackgroundColor = Theme.Role.Background;
	}

	/// <summary>
	/// Says which method and what is already known of it, then builds the
	/// fields for exactly that — called by whoever opens the page, before it
	/// is pushed.
	/// </summary>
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
		_initial = (model.Value, model.Holder, model.Name);
		Title = Strings.Web($"payoutMethods.kind.{Key(kind)}");
		Content = Build();
	}

	/// <summary>Presented over <paramref name="from"/>, in its own bar with Cancel.</summary>
	internal Task ShowAsync(Page from) =>
		Nav.PresentAsync(from, this, () => (model.Value, model.Holder, model.Name) != _initial);

	private View Build()
	{
		var error = Forms.Error();
		error.IsVisible = false;

		var fields = model.Kind == PayoutKind.Bank ? BankFields() : HandleFields();

		var name = Inputs.Entry(model.Kind == PayoutKind.Bank ? "Banca" : model.Kind.ToString());
		name.Text = model.Editing?.DisplayName ?? model.Name;
		name.TextChanged += (_, args) => model.Name = args.NewTextValue ?? "";

		var save = Buttons.Cta(
			Strings.Web(model.Editing is null ? "payoutMethods.add.submit" : "common.save"),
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
					await Nav.DismissAsync(this);
				}
			})
		);

		return Forms.Page([
			.. fields,
			Forms.Labelled(
				$"{Strings.Web("payoutMethods.displayName")} ({Strings.Web("common.optional")})",
				Inputs.Field(name)
			),
			error,
			save,
		]);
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
