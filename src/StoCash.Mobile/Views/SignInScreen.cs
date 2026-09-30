using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// Sign-in, laid out for a phone: content sits directly on the background.
///
/// The card this used to draw is a web pattern — on a desktop it separates a
/// form from a wide empty page, and there is no wide empty page here.
///
/// Spacing comes from margins, not from filler views. Nine empty BoxViews
/// used to hold this layout apart; each one was a real element that the layout
/// pass measured and arranged in order to draw nothing, which is the "reduce
/// the number of elements on a page" rule in .NET MAUI's performance guidance
/// almost word for word. The form itself is one grid — see Forms.Page.
/// </summary>
internal sealed class SignInScreen(SignInViewModel model, Func<RegisterScreen> register) : Screen
{
	protected override View Build()
	{
		var email = Inputs.Entry("tu@example.com", email: true);
		email.SetBinding(
			Entry.TextProperty,
			static (SignInViewModel vm) => vm.Email,
			mode: BindingMode.TwoWay
		);

		var password = Inputs.Entry("••••••••", password: true);
		password.SetBinding(
			Entry.TextProperty,
			static (SignInViewModel vm) => vm.Password,
			mode: BindingMode.TwoWay
		);

		var error = Forms.Error();
		error.SetBinding(Label.TextProperty, static (SignInViewModel vm) => vm.Error);
		error.SetBinding(
			VisualElement.IsVisibleProperty,
			static (SignInViewModel vm) => vm.HasError
		);

		var wordmark = new Label
		{
			Text = "sto.cash",
			TextColor = Theme.Ink.Default,
			FontFamily = Theme.Type.SansBold,
			FontSize = 40,
			Margin = new Thickness(0, 96, 0, 0),
		};

		var tagline = new Label
		{
			Text = Strings.Get(Strings.AppTagline),
			TextColor = Theme.Ink.I700,
			FontFamily = Theme.Type.Sans,
			FontSize = 16,
			Margin = new Thickness(0, 6, 0, 34),
		};

		var cta = Buttons.Cta($"{Strings.Get(Strings.AuthSignIn)} →", model.SubmitCommand);
		cta.Margin = new Thickness(0, 8, 0, 10);

		var page = Forms.Page(
			wordmark,
			tagline,
			Forms.Labelled(Strings.Get(Strings.CommonEmail), Inputs.Field(email)),
			Forms.Labelled(Strings.Get(Strings.CommonPassword), Inputs.Field(password)),
			Inputs.Reveal(password),
			error,
			cta,
			Buttons.Outline(
				Strings.Get(Strings.AuthNoAccount),
				new Command(async () => await Navigation.PushAsync(Chrome.Detail(register())))
			)
		);

		page.BindingContext = model;
		page.Padding = new Thickness(Forms.Gutter, 0);
		return page;
	}
}
