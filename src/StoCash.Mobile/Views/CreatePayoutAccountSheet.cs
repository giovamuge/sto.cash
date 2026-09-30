using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>Adding a payout account, presented as a native card.</summary>
internal sealed class CreatePayoutAccountSheet(CreatePayoutAccountViewModel model) : Sheet
{
	protected override View Build()
	{
		model.Created = CompleteAsync;

		var name = Forms.Bound<CreatePayoutAccountViewModel>(
			"Conto principale",
			static vm => vm.DisplayName,
			(vm, v) => vm.DisplayName = v
		);
		var iban = Forms.Bound<CreatePayoutAccountViewModel>(
			"IT60X0542811101000000123456",
			static vm => vm.Iban,
			(vm, v) => vm.Iban = v
		);
		var holder = Forms.Bound<CreatePayoutAccountViewModel>(
			"Mario Rossi",
			static vm => vm.HolderName,
			(vm, v) => vm.HolderName = v
		);
		var paypal = Forms.Bound<CreatePayoutAccountViewModel>(
			"@handle",
			static vm => vm.PayPalHandle,
			(vm, v) => vm.PayPalHandle = v
		);

		var error = Forms.Error();
		error.SetBinding(Label.TextProperty, static (CreatePayoutAccountViewModel vm) => vm.Error);
		error.SetBinding(
			VisualElement.IsVisibleProperty,
			static (CreatePayoutAccountViewModel vm) => vm.HasError
		);

		var page = Forms.Page(
			Forms.Heading(Strings.Get(Strings.AccountsNew)),
			Forms.Labelled(Strings.Get(Strings.AccountsName), Inputs.Field(name)),
			Forms.Labelled("IBAN", Inputs.Field(iban)),
			Forms.Labelled(Strings.Get(Strings.AccountsHolder), Inputs.Field(holder)),
			Forms.Labelled("PayPal", Inputs.Field(paypal)),
			error,
			Buttons.Cta($"{Strings.Get(Strings.CommonSave)} →", model.SubmitCommand),
			Buttons.Outline(
				Strings.Get(Strings.CommonCancel),
				new Command(async () => await DismissAsync())
			)
		);

		page.BindingContext = model;
		return page;
	}
}
