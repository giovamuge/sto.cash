using StoCash.Domain.Notifications;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>Gmail directly, through Google's own consent screen.</summary>
internal sealed partial class ConnectScreen
{
	/// <summary>
	/// One button to Google's own consent screen: the owner grants read-only
	/// access there, so nothing is typed here but, optionally, which account
	/// Google should preselect. What StoCash will and will not do is stated
	/// right above the button.
	/// </summary>
	private View DirectForm()
	{
		var address = Inputs.Entry("mario.rossi@gmail.com", email: true);
		address.Keyboard = Keyboard.Email;

		View Promise(string key) =>
			Rows.Row(
				Strings.Web($"connect.direct.promise.{key}"),
				leading: Rows.Icon("✓", Theme.Role.Success)
			);

		return new VerticalStackLayout
		{
			Spacing = 24,
			Children =
			{
				Rows.Group(
					null,
					Strings.Web("connect.direct.intro"),
					Promise("readOnly"),
					Promise("onlyMatching"),
					Promise("encrypted"),
					Promise("revoke")
				),
				Forms.Stack(
					Forms.Labelled(Strings.Web("connect.direct.address"), Inputs.Field(address)),
					Forms.Note(Strings.Web("connect.direct.addressHint")),
					Buttons.Cta(
						Strings.Web("connect.direct.submit"),
						new Command(async () =>
							await DoAsync(() => model.ConnectGmailAsync(address.Text))
						)
					)
				),
			},
		};
	}
}
