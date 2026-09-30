using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// The owner's permanent link, sto.cash/{slug}. First visit: set it up, one
/// decision per step — the name, what it shows, whether it asks for a code.
/// Every visit after: the link ready to send, and its settings on one screen,
/// since editing is about changing one thing and saving.
/// </summary>
internal sealed partial class LinkScreen(LinkViewModel model, Func<PayoutMethodSheet> method)
	: Screen
{
	private readonly VerticalStackLayout _page = new() { Spacing = 16 };
	private int _step;

	protected override string? Heading => Strings.Web("link.title");

	internal override async ValueTask OnShownAsync()
	{
		Render(await model.LoadAsync());
	}

	protected override View Build() =>
		new ScrollView
		{
			Content = _page,
			Padding = new Thickness(Forms.Gutter, 12, Forms.Gutter, 32),
		};

	private void Render(string? error = null, bool saved = false)
	{
		_page.Children.Clear();
		_page.Children.Add(Forms.Note(Strings.Web("link.subtitle")));

		if (saved)
		{
			_page.Children.Add(Notices.Success(Strings.Web("link.saved")));
		}

		if (error is not null)
		{
			_page.Children.Add(Notices.Error(Strings.Web(error)));
		}

		if (model.Accounts.Count == 0)
		{
			_page.Children.Add(Surfaces.Card(Forms.Note(Strings.Web("link.firstAccount"))));
			_page.Children.Add(
				Buttons.Cta(
					$"{Strings.Web("payoutMethods.add.title")} →",
					new Command(async () =>
					{
						var sheet = method();
						sheet.Prepare(Client.Rules.PayoutKind.Bank, null, null, model.DisplayName);
						await Present(sheet, async () => Render(await model.LoadAsync()));
					})
				)
			);
			return;
		}

		if (model.Profile is { } profile)
		{
			if (profile.IsPublished && model.Link is { } link)
			{
				_page.Children.Add(
					ShareCard.Build(
						Strings.Web("share.profileTitle"),
						link,
						Strings.Web("share.profileSubject", ("name", profile.DisplayName)),
						Strings.Web("share.profileMessage"),
						Strings.Web(
							profile.RequiresPasscode
								? "share.profileHintProtected"
								: "share.profileHint"
						)
					)
				);
			}
			else
			{
				_page.Children.Add(Notices.Info(Strings.Web("link.hiddenNotice")));
			}

			_page.Children.Add(
				new HorizontalStackLayout
				{
					Spacing = 8,
					Children =
					{
						Pills.Badge(
							Strings.Web(
								profile.IsPublished ? "link.status.published" : "link.status.hidden"
							),
							profile.IsPublished ? Theme.Moss : Theme.Ink.Default,
							Theme.Paper.P50
						),
						Pills.Badge(
							Strings.Web(
								profile.RequiresPasscode
									? "link.status.protected"
									: "link.status.open"
							),
							Theme.Paper.P50,
							Theme.Ink.Default
						),
					},
				}
			);

			_page.Children.Add(Surfaces.Section(Strings.Web("link.steps.link"), NameFields()));
			_page.Children.Add(
				Surfaces.Section(Strings.Web("link.steps.show"), ShowFields(withPublish: true))
			);
			_page.Children.Add(
				Surfaces.Section(Strings.Web("link.steps.protect"), ProtectFields())
			);
			_page.Children.Add(SaveButton(Strings.Web("common.save")));
			return;
		}

		// First setup: one decision per step.
		_page.Children.Add(
			Steps.Bar(
				[
					Strings.Web("link.steps.link"),
					Strings.Web("link.steps.show"),
					Strings.Web("link.steps.protect"),
				],
				_step
			)
		);
		_page.Children.Add(
			_step switch
			{
				0 => NameFields(),
				1 => ShowFields(withPublish: false),
				_ => ProtectFields(),
			}
		);

		var buttons = new VerticalStackLayout { Spacing = 8 };
		buttons.Children.Add(
			_step < 2
				? Buttons.Cta(
					$"{Strings.Web("link.next")} →",
					new Command(() =>
					{
						_step++;
						Render();
					})
				)
				: SaveButton(Strings.Web("link.create"))
		);
		if (_step > 0)
		{
			buttons.Children.Add(
				Buttons.Outline(
					$"← {Strings.Web("common.back")}",
					new Command(() =>
					{
						_step--;
						Render();
					})
				)
			);
		}
		_page.Children.Add(buttons);
	}

	private Button SaveButton(string label) =>
		Buttons.Cta(
			$"{label} →",
			new Command(async () =>
			{
				var failure = await model.SaveAsync();
				if (failure is null)
				{
					_step = 0;
					await model.LoadAsync();
				}
				Render(failure, saved: failure is null);
			})
		);
}
