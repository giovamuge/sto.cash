using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>The API keys: listed, created (live or test) and revoked.</summary>
internal sealed partial class DevelopersScreen
{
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
				trailing: key.RevokedAt is not null
						? Pills.Badge(Strings.Web("settings.apiKeys.revoked"), Theme.Role.Tertiary)
					: key.Test
						? Pills.Badge(
							Strings.Web("settings.apiKeys.testBadge"),
							Theme.Role.Secondary
						)
					: null,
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
					() => _ = CreateAsync(test: false)
				),
				Rows.Action(
					Typography.Sentence(Strings.Web("settings.apiKeys.test")),
					() => _ = CreateAsync(test: true)
				),
			]
		);
	}

	/// <summary>
	/// A key needs only a name: the system's own prompt asks for it, and for a
	/// test key says what one is.
	/// </summary>
	private async Task CreateAsync(bool test)
	{
		var name = await DisplayPromptAsync(
			Strings.Web(test ? "settings.apiKeys.test" : "settings.apiKeys.title"),
			Strings.Web(test ? "settings.apiKeys.testHint" : "settings.apiKeys.name"),
			Strings.Web("common.create"),
			Strings.Web("common.cancel")
		);
		if (string.IsNullOrWhiteSpace(name))
		{
			return;
		}

		await model.CreateKeyAsync(name, test);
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
