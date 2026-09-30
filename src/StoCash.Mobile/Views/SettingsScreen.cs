using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>Who is signed in, and the way out.</summary>
internal sealed class SettingsScreen(ProfileViewModel model) : Screen
{
	protected override string? Heading => Strings.Get(Strings.SettingsTitle);

	internal override ValueTask OnShownAsync() => new(model.LoadAsync());

	protected override View Build()
	{
		// Bound at the call site: the compiled-binding generator needs a lambda
		// literal, not a delegate handed to a helper.
		var name = Value(Theme.Type.SansBold);
		name.SetBinding(Label.TextProperty, static (ProfileViewModel vm) => vm.DisplayName);

		var email = Value(Theme.Type.Mono);
		email.SetBinding(Label.TextProperty, static (ProfileViewModel vm) => vm.Email);

		var error = Forms.Error();
		error.SetBinding(Label.TextProperty, static (ProfileViewModel vm) => vm.Error);
		error.SetBinding(
			VisualElement.IsVisibleProperty,
			static (ProfileViewModel vm) => vm.HasError
		);

		var page = Forms.Page(
			Forms.Labelled(Strings.Get(Strings.AuthDisplayName), name),
			Forms.Labelled(Strings.Get(Strings.CommonEmail), email),
			error,
			Buttons.Danger(Strings.Get(Strings.AuthSignOut), model.SignOutCommand)
		);

		page.BindingContext = model;
		return page;
	}

	private static Label Value(string font) =>
		new()
		{
			TextColor = Theme.Ink.Default,
			FontFamily = font,
			FontSize = 15,
		};
}
