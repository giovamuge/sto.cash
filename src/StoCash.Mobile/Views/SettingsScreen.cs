using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// Who is signed in, how they appear to payers, integrations, and the way out —
/// the console's Settings, section for section.
/// </summary>
internal sealed class SettingsScreen(ProfileViewModel model) : Screen
{
	private readonly VerticalStackLayout _page = new() { Spacing = 16 };

	protected override string? Heading => Strings.Web("settings.title");

	internal override async ValueTask OnShownAsync()
	{
		await model.LoadAsync();
		Render();
	}

	protected override View Build() =>
		new ScrollView
		{
			Content = _page,
			Padding = new Thickness(Forms.Gutter, 12, Forms.Gutter, 32),
		};

	private void Render(bool saved = false)
	{
		_page.Children.Clear();
		_page.Children.Add(Forms.Note(Strings.Web("settings.subtitle")));

		if (saved)
		{
			_page.Children.Add(Notices.Success(Strings.Web("settings.saved")));
		}

		if (model.Error is { } error)
		{
			_page.Children.Add(Notices.Error(Strings.Web(error)));
		}

		if (model.User is not { } user)
		{
			return;
		}

		var name = Inputs.Entry("Mario Rossi");
		name.Text = user.DisplayName;
		var callback = Inputs.Entry(
			"https://example.com/paid?token={token}",
			keyboard: Keyboard.Url
		);
		callback.Text = user.DefaultCallbackUrl;

		_page.Children.Add(
			Surfaces.Section(
				Strings.Web("settings.profile"),
				new VerticalStackLayout
				{
					Spacing = 8,
					Children =
					{
						Pills.Badge(
							Strings.Web(
								user.EmailVerified
									? "settings.emailVerified"
									: "settings.emailNotVerified"
							),
							user.EmailVerified ? Theme.Moss : Theme.Paper.P50,
							user.EmailVerified ? Theme.Paper.P50 : Theme.Ink.Default
						),
						Surfaces.MicroLabel(Strings.Web("settings.email")),
						Surfaces.Body(user.Email),
						Surfaces.MicroLabel(Strings.Web("settings.displayName")),
						Inputs.Field(name),
						Forms.Note(Strings.Web("settings.displayNameHint")),
						Surfaces.MicroLabel(Strings.Web("settings.callbackUrl")),
						Inputs.Field(callback),
						Forms.Note(Strings.Web("settings.callbackUrlHint")),
						Buttons.Cta(
							Strings.Web("common.save"),
							new Command(async () =>
							{
								await model.SaveAsync(name.Text ?? "", callback.Text ?? "");
								Render(saved: model.Error is null);
							})
						),
					},
				}
			)
		);

		_page.Children.Add(Surfaces.Section(Strings.Web("settings.apiKeys.title"), Keys()));

		_page.Children.Add(
			Buttons.Outline(
				Strings.Web("settings.signOut"),
				new Command(async () => await model.SignOutAsync())
			)
		);
		_page.Children.Add(
			Buttons.Danger(
				Strings.Web("settings.signOutEverywhere"),
				new Command(async () => await model.SignOutEverywhereAsync())
			)
		);
	}

	private View Keys()
	{
		var body = new VerticalStackLayout
		{
			Spacing = 8,
			Children = { Forms.Note(Strings.Web("settings.apiKeys.hint")) },
		};

		if (model.IssuedSecret is { } secret)
		{
			body.Children.Add(Notices.Alert(Strings.Web("settings.apiKeys.secretOnce")));
			body.Children.Add(
				Buttons.Honey(
					$"{Strings.Web("common.copy")}: {secret[..Math.Min(12, secret.Length)]}…",
					new Command(async () =>
					{
						await Clipboard.Default.SetTextAsync(secret);
						await Feedback.CopiedAsync();
					})
				)
			);
		}

		if (model.Keys.Count == 0)
		{
			body.Children.Add(Forms.Note(Strings.Web("settings.apiKeys.empty")));
		}

		foreach (var key in model.Keys)
		{
			var line =
				$"{key.Name} · {key.KeyPreview}… · {Strings.Web("settings.apiKeys.lastUsed")} "
				+ (
					key.LastUsedAt is { } used
						? Money.DateTime(used)
						: Strings.Web("settings.apiKeys.never")
				);
			body.Children.Add(Forms.Note(line));
			body.Children.Add(
				key.RevokedAt is null
					? Confirm.Build(
						Strings.Web("settings.apiKeys.revoke"),
						Strings.Web("settings.apiKeys.revoke") + "?",
						Strings.Web("common.cancel"),
						async () =>
						{
							await model.RevokeKeyAsync(key.Id);
							Render();
						}
					)
					: Pills.Badge(
						Strings.Web("settings.apiKeys.revoked"),
						Theme.Ink.Default,
						Theme.Paper.P50
					)
			);
		}

		var name = Inputs.Entry(Strings.Web("settings.apiKeys.name"));
		body.Children.Add(Inputs.Field(name));
		body.Children.Add(
			Buttons.Outline(
				Strings.Web("settings.apiKeys.create"),
				new Command(async () =>
				{
					if (string.IsNullOrWhiteSpace(name.Text))
					{
						return;
					}

					await model.CreateKeyAsync(name.Text);
					Render();
				})
			)
		);

		return body;
	}
}
