using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>
/// Is the page visible, does it ask for a code — two switches, each saved as
/// it changes. Turning the code on asks for its six digits; turning it off
/// asks first, since it opens the page to anyone holding the link.
/// </summary>
internal sealed partial class PublicProfileScreen
{
	private View Switches(ProfileResponse profile) =>
		new VerticalStackLayout
		{
			Spacing = 28,
			Children =
			{
				Rows.Group(
					null,
					profile.IsPublished ? null : Strings.Web("profile.visibleOff"),
					Rows.Toggle(
						Strings.Web("link.published"),
						profile.IsPublished,
						on => _ = ApplyAsync(model.SetVisibleAsync(on))
					)
				),
				Rows.Group(
					null,
					profile.RequiresPasscode ? Strings.Web("profile.protectOn") : null,
					Rows.Toggle(
						Strings.Web("link.passcode.protect"),
						profile.RequiresPasscode,
						on => _ = (on ? SetCodeAsync() : RemoveCodeAsync())
					),
					profile.RequiresPasscode
						? Rows.Row(
							Strings.Web("link.passcode.change"),
							tapped: () => _ = SetCodeAsync()
						)
						: null
				),
			},
		};

	/// <summary>Six digits through the system's own prompt; cancelling leaves things as they were.</summary>
	private async Task SetCodeAsync()
	{
		var code = await DisplayPromptAsync(
			Strings.Web("profile.codeTitle"),
			Strings.Web("profile.codeMessage"),
			Strings.Web("common.save"),
			Strings.Web("common.cancel"),
			"••••••",
			maxLength: 6,
			keyboard: Keyboard.Numeric
		);
		if (code is null)
		{
			Render();
			return;
		}

		if (code.Length != 6 || !code.All(char.IsAsciiDigit))
		{
			await DisplayAlertAsync(Strings.Web("link.errors.passcode"), null, "OK");
			Render();
			return;
		}

		await ApplyAsync(model.SetCodeAsync(code));
	}

	private async Task RemoveCodeAsync()
	{
		var remove = Strings.Web("link.passcode.remove");
		var choice = await DisplayActionSheetAsync(
			Strings.Web("profile.removeCodeConfirm"),
			Strings.Web("common.cancel"),
			remove
		);
		if (choice != remove)
		{
			Render();
			return;
		}

		await ApplyAsync(model.SetCodeAsync(null));
	}

	/// <summary>Saves, then redraws from what the server now says — a failed save shows its reason.</summary>
	private async Task ApplyAsync(Task<string?> save) => Render(await save);
}
