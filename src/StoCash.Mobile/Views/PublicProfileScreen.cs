using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// The Profile tab: the owner as payers see them — photo, name, their link —
/// with the link ready to share, two switches saved as they change (is the
/// page visible, does it ask for a code), and one row to edit the rest.
/// Settings sit behind the gear in the bar, as in most iOS apps.
/// </summary>
internal sealed partial class PublicProfileScreen(
	LinkViewModel model,
	Func<ProfileEditPage> edit,
	Func<SettingsScreen> settings,
	Func<AddAccountPage> addAccount,
	Func<CodesScreen> codes
) : Screen
{
	private readonly VerticalStackLayout _page = new()
	{
		Spacing = 28,
		Padding = new Thickness(Theme.Metric.Gutter, 8, Theme.Metric.Gutter, 40),
	};

	private BarButton? _gear;

	protected override string? Heading => Strings.Web("link.title");

	internal override async ValueTask OnShownAsync()
	{
		var error = await model.LoadAsync();
		await model.LoadAvatarAsync();
		Render(error);
	}

	protected override View Build()
	{
		_gear = new BarButton(
			this,
			Strings.Web("profile.settings"),
			() => Nav.PushAsync(this, Chrome.Detail(settings())),
			"gearshape"
		);
		return new ScrollView { Content = _page };
	}

	private void Render(string? error = null)
	{
		_page.Children.Clear();
		if (error is not null)
		{
			_page.Children.Add(Notices.Error(Strings.Web(error)));
		}

		_page.Children.Add(Header());

		if (model.Accounts.Count == 0)
		{
			_page.Children.Add(
				Rows.Group(
					null,
					Strings.Web("link.firstAccount"),
					Rows.Action(
						$"+ {Strings.Web("payoutMethods.add.title")}",
						() => _ = addAccount().ShowAsync(this, model.DisplayName)
					)
				)
			);
			return;
		}

		if (model.Profile is not { } profile)
		{
			var create = Buttons.Cta(
				Strings.Web("link.create"),
				new Command(async () => await edit().ShowAsync(this))
			);
			_page.Children.Add(create);
			return;
		}

		if (profile.IsPublished && model.Link is { } link)
		{
			_page.Children.Add(
				ShareCard.Build(
					null,
					link,
					Strings.Web("share.profileSubject", ("name", profile.DisplayName)),
					Strings.Web("share.profileMessage"),
					null
				)
			);
		}

		_page.Children.Add(Switches(profile));
		_page.Children.Add(
			Rows.Group(
				null,
				null,
				Rows.Row(Strings.Web("link.edit"), tapped: () => _ = edit().ShowAsync(this))
			)
		);
		_page.Children.Add(
			Rows.Group(
				null,
				Strings.Web("link.codesHint"),
				Rows.Row(
					Strings.Web("link.codesTitle"),
					tapped: () => _ = Nav.PushAsync(this, Chrome.Detail(codes()))
				)
			)
		);
	}
}
