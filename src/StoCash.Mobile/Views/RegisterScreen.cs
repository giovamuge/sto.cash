using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// Creating the account. No header and no section bar: like sign-in, it owns
/// the screen until there is an account to put a bar around.
/// </summary>
internal sealed class RegisterScreen(RegisterViewModel model) : Screen
{
	protected override View Build()
	{
		var email = Inputs.Entry("tu@example.com", email: true);
		email.SetBinding(
			Entry.TextProperty,
			static (RegisterViewModel vm) => vm.Email,
			mode: BindingMode.TwoWay
		);

		var password = Inputs.Entry("••••••••", password: true);
		password.SetBinding(
			Entry.TextProperty,
			static (RegisterViewModel vm) => vm.Password,
			mode: BindingMode.TwoWay
		);

		var name = Inputs.Entry("Mario Rossi");
		name.SetBinding(
			Entry.TextProperty,
			static (RegisterViewModel vm) => vm.DisplayName,
			mode: BindingMode.TwoWay
		);

		var error = Forms.Error();
		error.SetBinding(Label.TextProperty, static (RegisterViewModel vm) => vm.Error);
		error.SetBinding(
			VisualElement.IsVisibleProperty,
			static (RegisterViewModel vm) => vm.HasError
		);

		var signIn = Buttons.Plain(
			Strings.Get(Strings.AuthHaveAccount),
			new Command(async () => await Nav.PopAsync(this))
		);
		signIn.HorizontalOptions = LayoutOptions.Center;

		var page = Forms.Page(
			Forms.Heading(Strings.Get(Strings.AuthSignUp)),
			Forms.Labelled(Strings.Get(Strings.CommonEmail), Inputs.Field(email)),
			Forms.Labelled(Strings.Get(Strings.CommonPassword), Inputs.Field(password)),
			Forms.Labelled(Strings.Get(Strings.AuthDisplayName), Inputs.Field(name)),
			error,
			Buttons.Cta(Strings.Get(Strings.AuthSignUp), model.SubmitCommand),
			signIn
		);

		page.BindingContext = model;
		return page;
	}
}
