using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// The console's Settings as iOS Settings is laid out: who is signed in on
/// top, a row per subject that drills in, the ways out at the bottom with the
/// destructive one alone in its own group. No field is edited on this page.
/// </summary>
internal sealed partial class SettingsScreen(
	ProfileViewModel model,
	Func<ProfileScreen> profile,
	Func<DevelopersScreen> developers,
	Func<MailScreen> mail
) : Screen
{
	private readonly VerticalStackLayout _page = new()
	{
		Spacing = 32,
		Padding = new Thickness(Theme.Metric.Gutter, 16, Theme.Metric.Gutter, 32),
	};

	protected override string? Heading => Strings.Web("settings.title");

	internal override async ValueTask OnShownAsync()
	{
		await model.LoadAsync();
		Render();
	}

	protected override View Build() => new ScrollView { Content = _page };

	private void Render()
	{
		_page.Children.Clear();

		if (model.Error is { } error)
		{
			_page.Children.Add(Notices.Error(Strings.Web(error)));
		}

		if (model.User is not { } user)
		{
			return;
		}

		var name = user.DisplayName is { Length: > 0 } display ? display : user.Email;
		_page.Children.Add(
			Rows.Group(
				null,
				null,
				Rows.Row(
					name,
					user.Email,
					leading: Rows.Icon(name[..1].ToUpperInvariant(), Theme.Role.Accent),
					tapped: () => Push(profile())
				)
			)
		);

		_page.Children.Add(
			Rows.Group(
				null,
				null,
				Rows.Row(
					Strings.Web("common.language"),
					leading: Rows.Icon("A", Theme.Role.Accent),
					trailing: Typography.Body(AppLanguage.Name, Theme.Role.Secondary),
					tapped: () => _ = AppLanguage.ChooseAsync(this)
				),
				Rows.Row(
					Strings.Web("inboxPage.title"),
					Strings.Web("inboxPage.subtitle"),
					leading: Rows.Icon("✉", Theme.Role.Accent),
					tapped: () => Push(mail())
				),
				Rows.Row(
					Strings.Web("settings.developers"),
					Strings.Web("settings.developersHint"),
					leading: Rows.Icon("{}", Theme.Role.Secondary),
					tapped: () => Push(developers())
				)
			)
		);

		if (model.Plan is { Plan: { } plan } current)
		{
			_page.Children.Add(PlanGroup(plan, current));
		}

		_page.Children.Add(
			Rows.Group(
				null,
				null,
				Rows.Action(Strings.Web("settings.signOut"), () => _ = model.SignOutAsync()),
				Rows.Action(
					Strings.Web("settings.signOutEverywhere"),
					() => _ = model.SignOutEverywhereAsync()
				)
			)
		);

		_page.Children.Add(
			Rows.Group(
				null,
				Strings.Web("settings.deleteAccount.hint"),
				Rows.Action(
					Strings.Web("settings.deleteAccount.submit"),
					() => _ = DeleteAccountAsync(),
					destructive: true
				)
			)
		);
	}

	private void Push(Screen screen) => _ = Nav.PushAsync(this, Chrome.Detail(screen));

	/// <summary>
	/// Deleting the account from inside the app — required wherever an
	/// account can be created (Apple HIG, App Review). Confirmed with an
	/// action sheet, the destructive choice marked as such.
	/// </summary>
	private async Task DeleteAccountAsync()
	{
		var delete = Strings.Web("settings.deleteAccount.submit");
		var choice = await DisplayActionSheetAsync(
			Strings.Web("settings.deleteAccount.confirm"),
			Strings.Web("settings.deleteAccount.keep"),
			delete
		);
		if (choice != delete)
		{
			return;
		}

		await model.DeleteAccountAsync();
		Render();
	}
}
