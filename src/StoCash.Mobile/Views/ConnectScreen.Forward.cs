using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;

namespace StoCash.Mobile.Views;

/// <summary>
/// Google's own gate. The confirmation Google mails to the ingest address — a
/// link, or a code in its older format — is intercepted by StoCash and appears
/// here by itself. Going on is always allowed: the probe at the end is the
/// proof, not this step.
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

		var code = mailbox.ForwardingConfirmationCode;
		var link = mailbox.ForwardingConfirmationUrl;
		if (code is null && link is null)
		{
			step.Children.Add(
				mailbox.ForwardingBlocked
					? Notices.Error(Strings.Web("connect.forward.blocked"))
					: Notices.Info(Strings.Web("connect.forward.waiting"))
			);
			step.Children.Add(Declaration(Strings.Web("connect.forward.alreadyConfirmed")));
			return step;
		}

		step.Children.Add(
			Rows.Group(
				Strings.Web("connect.forward.codeArrived"),
				Strings.Web("connect.forward.doNotForwardAll"),
				link is null
					? null
					: Buttons.Honey(
						Strings.Web("connect.forward.confirmLink"),
						new Command(() => _ = Launcher.Default.OpenAsync(link))
					),
				code is null ? null : Copyable(Strings.Web("connect.forward.pasteCode"), code)
			)
		);
		step.Children.Add(Declaration(Strings.Web("connect.forward.done")));
		return step;
	}

	/// <summary>
	/// Going on is the owner's word that Google's confirmation is done: nothing
	/// on sto.cash's side can see it. So what it declares, and whose the
	/// responsibility is, are said before the button — in one sentence, as on
	/// the console — and in full under it for whoever wants the whole wording.
	/// Google's message is shown above the moment it arrives; everything else
	/// the address received is in Mail, not in the way here.
	/// </summary>
	private View Declaration(string label) =>
		new VerticalStackLayout
		{
			Spacing = 12,
			Children =
			{
				Typography.Footnote(Strings.Web("connect.forward.declare.short")),
				Buttons.Cta($"{label} →", Confirmed()),
				Rows.Group(
					Strings.Web("connect.forward.declare.title"),
					Strings.Web("connect.forward.provenLater"),
					Rows.Row(Strings.Web("connect.forward.declare.what")),
					Rows.Row(Strings.Web("connect.forward.declare.responsibility"))
				),
			},
		};

	private Command Confirmed() =>
		new(() =>
		{
			model.ConfirmForwarding();
			Render();
		});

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
			},
			[.. model.Sources.Select(source => source.SenderPattern)]
		);
}
