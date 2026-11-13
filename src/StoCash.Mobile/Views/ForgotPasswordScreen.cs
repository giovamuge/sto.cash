using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// "Forgot your password": one field, then one sentence saying where to look.
/// The words are the console's own page, so the two read the same.
/// </summary>
internal sealed class ForgotPasswordScreen(ForgotPasswordViewModel model) : Screen
{
	protected override View Build()
	{
		var email = Inputs.Entry("tu@example.com", email: true);
		email.SetBinding(
			Entry.TextProperty,
			static (ForgotPasswordViewModel vm) => vm.Email,
			mode: BindingMode.TwoWay
		);

		var error = Forms.Error();
		error.SetBinding(Label.TextProperty, static (ForgotPasswordViewModel vm) => vm.Error);
		error.SetBinding(
			VisualElement.IsVisibleProperty,
			static (ForgotPasswordViewModel vm) => vm.HasError
		);

		// The form stays after sending: asking again is how a link that did
		// not arrive is sent once more.
		var sent = Notices.Success(Strings.Web("auth.forgotPassword.sent"));
		sent.SetBinding(
			VisualElement.IsVisibleProperty,
			static (ForgotPasswordViewModel vm) => vm.Sent
		);

		var back = Buttons.Plain(
			Strings.Web("auth.forgotPassword.backToSignIn"),
			new Command(async () => await Nav.PopAsync(this))
		);
		back.HorizontalOptions = LayoutOptions.Center;

		var page = Forms.Page(
			Forms.Heading(Strings.Web("auth.forgotPassword.title")),
			Forms.Note(Strings.Web("auth.forgotPassword.subtitle")),
			Forms.Labelled(Strings.Get(Strings.CommonEmail), Inputs.Field(email)),
			error,
			sent,
			Buttons.Cta(Strings.Web("auth.forgotPassword.submit"), model.SubmitCommand),
			back
		);

		page.BindingContext = model;
		return page;
	}
}
