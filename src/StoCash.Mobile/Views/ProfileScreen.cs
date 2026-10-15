using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>Who is signed in, and the name payers see.</summary>
internal sealed class ProfileScreen(ProfileViewModel model) : Screen
{
	private readonly VerticalStackLayout _page = new()
	{
		Spacing = 24,
		Padding = new Thickness(Theme.Metric.Gutter, 16, Theme.Metric.Gutter, 32),
	};

	protected override string? Heading => Strings.Web("settings.profile");

	internal override ValueTask OnShownAsync()
	{
		Render();
		return ValueTask.CompletedTask;
	}

	protected override View Build() => new ScrollView { Content = _page };

	private void Render(bool saved = false)
	{
		_page.Children.Clear();
		if (model.User is not { } user)
		{
			return;
		}

		if (saved)
		{
			_page.Children.Add(Notices.Success(Strings.Web("settings.saved")));
		}

		if (model.Error is { } error)
		{
			_page.Children.Add(Notices.Error(Strings.Web(error)));
		}

		_page.Children.Add(
			Rows.Group(
				null,
				null,
				Rows.Value(Strings.Web("settings.email"), user.Email),
				Rows.Row(
					Strings.Web(
						user.EmailVerified ? "settings.emailVerified" : "settings.emailNotVerified"
					),
					titleColor: user.EmailVerified ? Theme.Role.Success : Theme.Role.Warning
				)
			)
		);

		var name = Inputs.Entry("Mario Rossi");
		name.Text = user.DisplayName;
		_page.Children.Add(
			Forms.Stack([
				Forms.Labelled(Strings.Web("settings.displayName"), Inputs.Field(name)),
				Forms.Note(Strings.Web("settings.displayNameHint")),
				Buttons.Cta(
					Strings.Web("common.save"),
					new Command(async () =>
					{
						await model.SaveAsync(name.Text ?? "", user.DefaultCallbackUrl ?? "");
						Render(saved: model.Error is null);
					})
				),
			])
		);
	}
}
