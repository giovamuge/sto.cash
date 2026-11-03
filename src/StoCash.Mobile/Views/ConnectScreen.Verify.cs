using StoCash.Domain.Notifications;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;

namespace StoCash.Mobile.Views;

/// <summary>The probe on its way back through the filter, and the end.</summary>
internal sealed partial class ConnectScreen
{
	/// <summary>
	/// Waiting for the probe to land in the inbox below. Past a couple of
	/// minutes the causes behind nearly every probe that never came back are
	/// listed, most likely first; nothing turns into an error by itself, since
	/// a slow provider is still a working one.
	/// </summary>
	private View VerifyStep()
	{
		string[] causes =
			model.Mailbox?.Provider == FilterFormat.Gmail
				? ["filter", "rule", "forwarding", "spam"]
				: ["filter", "rule", "spam"];

		return new VerticalStackLayout
		{
			Spacing = 24,
			Children =
			{
				new ActivityIndicator
				{
					IsRunning = true,
					HorizontalOptions = LayoutOptions.Center,
				},
				Rows.Group(
					null,
					model.ProbeLate ? null : Strings.Web("connect.verify.hint"),
					Rows.Row(Strings.Web("connect.verify.waiting")),
					Rows.Action(
						Strings.Web("connect.verify.resend"),
						() => _ = DoAsync(model.ResendProbeAsync)
					),
					Rows.Action(
						$"← {Strings.Web("connect.verify.backToFilter")}",
						() =>
						{
							model.BackToFilter();
							_ = ReloadAsync();
						}
					)
				),
				model.ProbeLate
					? Rows.Group(
						Strings.Web("connect.verify.late"),
						null,
						[
							.. causes.Select(
								(cause, index) =>
									Instruction(
										index + 1,
										Strings.Web($"connect.verify.causes.{cause}")
									)
							),
						]
					)
					: new ContentView(),
				Inbox(),
			},
		};
	}

	/// <summary>
	/// The email is connected. Accounts are linked to it next, each from its
	/// own screen — straight back to the one this flow started from, when it
	/// did.
	/// </summary>
	private View DoneStep()
	{
		var close = Buttons.Plain(
			Strings.Web("connect.close"),
			new Command(async () => await Nav.PopAsync(this))
		);
		close.HorizontalOptions = LayoutOptions.Center;
		return new VerticalStackLayout
		{
			Spacing = 16,
			Children =
			{
				Notices.Success(
					Strings.Web("connect.done.message", ("address", model.Mailbox?.Address ?? ""))
				),
				Typography.Subhead(Strings.Web("connect.done.firstNotification")),
				Buttons.Cta(
					Strings.Web(
						model.AccountId is null
							? "connect.done.linkAccounts"
							: "connect.done.backToAccount"
					),
					new Command(async () => await Nav.PopAsync(this))
				),
				close,
			},
		};
	}
}
