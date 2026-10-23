using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// The callback every payment inherits, and API keys: what a script needs,
/// kept off the main Settings page that most owners never need it on.
/// </summary>
internal sealed class DevelopersScreen(ProfileViewModel model) : Screen
{
	private readonly VerticalStackLayout _page = new()
	{
		Spacing = 32,
		Padding = new Thickness(Theme.Metric.Gutter, 16, Theme.Metric.Gutter, 32),
	};

	protected override string? Heading => Strings.Web("settings.developers");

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

		var callback = Inputs.Entry(
			"https://example.com/paid?token={token}",
			keyboard: Keyboard.Url
		);
		callback.Text = user.DefaultCallbackUrl;
		_page.Children.Add(
			Forms.Stack([
				Forms.Labelled(Strings.Web("settings.callbackUrl"), Inputs.Field(callback)),
				Forms.Note(Strings.Web("settings.callbackUrlHint")),
				Buttons.Outline(
					Strings.Web("common.save"),
					new Command(async () =>
					{
						await model.SaveAsync(user.DisplayName ?? "", callback.Text ?? "");
						Render(saved: model.Error is null);
					})
				),
			])
		);

		if (model.IssuedSecret is { } secret)
		{
			_page.Children.Add(Notices.Alert(Strings.Web("settings.apiKeys.secretOnce")));
			_page.Children.Add(
				Rows.Group(
					null,
					null,
					Rows.Value(
						Strings.Web("common.copy"),
						secret,
						() => _ = Clipboard.Default.SetTextAsync(secret),
						mono: true
					)
				)
			);
		}

		_page.Children.Add(Keys());
	}

	private View Keys()
	{
		var rows = model.Keys.Select(key =>
			Rows.Row(
				key.Name,
				$"{key.KeyPreview}… · {Strings.Web("settings.apiKeys.lastUsed")} "
					+ (
						key.LastUsedAt is { } used
							? Money.DateTime(used)
							: Strings.Web("settings.apiKeys.never")
					),
				trailing: key.RevokedAt is null
					? null
					: Pills.Badge(Strings.Web("settings.apiKeys.revoked"), Theme.Role.Tertiary),
				tapped: key.RevokedAt is null ? () => _ = RevokeAsync(key.Id) : null,
				chevron: false
			)
		);

		return Rows.Group(
			Strings.Web("settings.apiKeys.title"),
			Strings.Web("settings.apiKeys.hint"),
			[
				.. rows,
				Rows.Action(
					Typography.Sentence(Strings.Web("settings.apiKeys.create")),
					() => _ = CreateAsync()
				),
			]
		);
	}

	/// <summary>A key needs only a name: the system's own prompt asks for it.</summary>
	private async Task CreateAsync()
	{
		var name = await DisplayPromptAsync(
			Strings.Web("settings.apiKeys.title"),
			Strings.Web("settings.apiKeys.name"),
			Strings.Web("common.create"),
			Strings.Web("common.cancel")
		);
		if (string.IsNullOrWhiteSpace(name))
		{
			return;
		}

		await model.CreateKeyAsync(name);
		Render();
	}

	private async Task RevokeAsync(Guid id)
	{
		var revoke = Typography.Sentence(Strings.Web("settings.apiKeys.revoke"));
		if (await DisplayActionSheetAsync(null, Strings.Web("common.cancel"), revoke) == revoke)
		{
			await model.RevokeKeyAsync(id);
			Render();
		}
	}
}
