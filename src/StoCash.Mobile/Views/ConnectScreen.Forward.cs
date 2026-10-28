using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;

namespace StoCash.Mobile.Views;

/// <summary>
/// Google's own gate. The code Google mails to the ingest address is
/// intercepted by StoCash and appears here by itself.
/// </summary>
internal sealed partial class ConnectScreen
{
	private const string GmailForwarding = "https://mail.google.com/mail/u/0/#settings/fwdandpop";

	private View ForwardStep()
	{
		var mailbox = model.Mailbox!;
		var step = new VerticalStackLayout
		{
			Spacing = 24,
			Children =
			{
				Notices.Info(Strings.Get(Strings.ConnectDesktopOnly)),
				Rows.Group(
					null,
					null,
					Instruction(
						1,
						Strings.Web("connect.forward.openSettings"),
						() => _ = Launcher.Default.OpenAsync(GmailForwarding)
					),
					// Only a forwarding mailbox reaches this step, and it always has one.
					Copyable(
						$"2 · {Strings.Web("connect.forward.addAddress")}",
						mailbox.IngestAddress ?? string.Empty
					),
					Instruction(3, Strings.Web("connect.forward.waitCode"))
				),
			},
		};

		if (mailbox.ForwardingConfirmationCode is not { } code)
		{
			step.Children.Add(
				mailbox.ForwardingBlocked
					? Notices.Error(Strings.Web("connect.forward.blocked"))
					: Notices.Info(Strings.Web("connect.forward.waiting"))
			);
			step.Children.Add(Inbox());
			return step;
		}

		step.Children.Add(
			Rows.Group(
				Strings.Web("connect.forward.codeArrived"),
				Strings.Web("connect.forward.doNotForwardAll"),
				Copyable(Strings.Web("connect.forward.pasteCode"), code)
			)
		);
		step.Children.Add(
			Buttons.Cta(
				Strings.Web("connect.forward.done"),
				new Command(() =>
				{
					model.ConfirmForwarding();
					Render();
				})
			)
		);
		step.Children.Add(Inbox());
		return step;
	}

	/// <summary>The sto.cash inbox, where Google's message and the test arrive.</summary>
	private View Inbox() =>
		MailboxInboxGroup.Build(
			model.Inbox,
			model.Mailbox?.IngestAddress,
			model.Mailbox?.ForwardingConfirmationUrl,
			id =>
			{
				var screen = payment();
				screen.PaymentId = id;
				return Nav.PushAsync(this, Chrome.Detail(screen));
			}
		);
}
