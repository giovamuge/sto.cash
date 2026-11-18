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
internal sealed class SignInScreen(
	SignInViewModel model,
	Func<RegisterScreen> register,
	Func<ForgotPasswordScreen> forgotPassword
) : Screen
{
	/// <summary>"Continue with …", one per provider the API offers; empty until loaded.</summary>
	private readonly VerticalStackLayout _providers = new() { Spacing = 12, IsVisible = false };

	internal override async ValueTask OnShownAsync()
	{
		var providers = await model.LoadProvidersAsync();
		_providers.Children.Clear();
		if (providers.Count == 0)
		{
			_providers.IsVisible = false;
			return;
		}

		_providers.Children.Add(
			Typography.Callout(Strings.Web("auth.providers.divider"), Theme.Role.Secondary)
		);
		foreach (var provider in providers)
		{
			_providers.Children.Add(
				Buttons.Outline(
					Strings.Web("auth.providers.continueWith", ("provider", NameOf(provider))),
					model.SignInWithCommand,
					provider
				)
			);
		}
		_providers.IsVisible = true;
	}

	/// <summary>Brand names, as the console spells them (provider-buttons.tsx).</summary>
	private static string NameOf(string provider) =>
		provider switch
		{
			"google" => "Google",
			"github" => "GitHub",
			"apple" => "Apple",
			_ => provider,
		};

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

		// The coin beside the name, as on the console and the home screen.
		var wordmark = new HorizontalStackLayout
		{
			Spacing = 10,
			Margin = new Thickness(0, 96, 0, 0),
			Children =
			{
				new Image
				{
					Source = "brand_coin.png",
					WidthRequest = 40,
					HeightRequest = 40,
					VerticalOptions = LayoutOptions.Center,
				},
				Typography.LargeTitle("sto.cash"),
			},
		};
		SemanticProperties.SetDescription(wordmark, "sto.cash");

		var tagline = Typography.Callout(Strings.Get(Strings.AppTagline), Theme.Role.Secondary);
		tagline.Margin = new Thickness(0, 6, 0, 12);

		var signUp = Buttons.Plain(
			Strings.Get(Strings.AuthNoAccount),
			new Command(async () => await Nav.PushAsync(this, Chrome.Detail(register())))
		);
		signUp.HorizontalOptions = LayoutOptions.Center;

		var forgot = Buttons.Plain(
			Strings.Get(Strings.AuthForgotPassword),
			new Command(async () => await Nav.PushAsync(this, Chrome.Detail(forgotPassword())))
		);
		forgot.HorizontalOptions = LayoutOptions.Center;

		var cta = Buttons.Cta($"{Strings.Get(Strings.AuthSignIn)}", model.SubmitCommand);

		var page = Forms.Page(
			wordmark,
			tagline,
			Forms.Labelled(Strings.Get(Strings.CommonEmail), Inputs.Field(email)),
			Forms.Labelled(Strings.Get(Strings.CommonPassword), Inputs.Field(password)),
			Inputs.Reveal(password),
			error,
			cta,
			_providers,
			forgot,
			signUp
		);

		page.BindingContext = model;
		page.Padding = new Thickness(Theme.Metric.Gutter, 0);
		return page;
	}
}
