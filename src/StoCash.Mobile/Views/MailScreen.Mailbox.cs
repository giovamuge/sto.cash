using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>One email's group, its tools, and leaving it.</summary>
internal sealed partial class MailScreen
{
	/// <summary>
	/// The header names the email; the footer says whether its setup is
	/// finished, which is the one thing about it worth reading. An unfinished
	/// email resumes; a finished one can send its test again.
	/// </summary>
	private View Mailbox(ConnectedMailboxResponse mailbox)
	{
		var direct = mailbox.Method == MailboxMethod.Direct;
		var unfinished = !direct && mailbox.State == EmailConnectionState.Pending;
		var linked = model.Linked(mailbox).ToList();

		return Rows.Group(
			direct ? $"{mailbox.Address} · {Strings.Web("email.direct")}" : mailbox.Address,
			unfinished ? Strings.Web("email.unfinished")
				: linked.Count == 0 ? Strings.Web("email.noAccounts")
				: null,
			[
				.. linked.Select(pair => Row(pair.Account, pair.Source, mailbox)),
				.. model
					.Unlinked(mailbox)
					.Select(source =>
						Rows.Action(
							$"{Strings.Web("email.removeSender")} {source.SenderPattern}",
							() => _ = RemoveSenderAsync(source),
							destructive: true
						)
					),
				unfinished
					? Rows.Action(
						$"{Strings.Web("email.resume")} →",
						() => _ = OpenConnectAsync(mailbox.Id)
					)
				: direct ? null
				: Rows.Action(Strings.Web("email.resend"), () => _ = ResendAsync(mailbox)),
				Rows.Action(
					Strings.Web(direct ? "email.disconnect" : "email.remove"),
					() => _ = RemoveAsync(mailbox),
					destructive: true
				),
			]
		);
	}

	private async Task ResendAsync(ConnectedMailboxResponse mailbox)
	{
		await model.ResendProbeAsync(mailbox);
		Render();
	}

	private async Task RemoveSenderAsync(NotificationSourceResponse source)
	{
		var remove = Strings.Web("email.removeSender");
		var choice = await DisplayActionSheetAsync(
			Strings.Web("email.removeSenderConfirm"),
			Strings.Web("email.keep"),
			remove
		);
		if (choice != remove)
		{
			return;
		}

		await model.RemoveSenderAsync(source);
		Render();
	}

	/// <summary>
	/// A direct connection is revoked at Google; a forwarding one is removed
	/// with its detection and inbox, and the owner reminded that the forwarding
	/// and filter in their own mail are theirs to delete.
	/// </summary>
	private async Task RemoveAsync(ConnectedMailboxResponse mailbox)
	{
		var direct = mailbox.Method == MailboxMethod.Direct;
		var remove = Strings.Web(direct ? "email.disconnect" : "email.remove");
		var choice = await DisplayActionSheetAsync(
			Strings.Web(direct ? "email.disconnectConfirm" : "email.removeConfirm"),
			Strings.Web("email.keep"),
			remove
		);
		if (choice != remove)
		{
			return;
		}

		await model.RemoveAsync(mailbox);
		Render();
	}
}
