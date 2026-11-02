using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>One email's group, and leaving it.</summary>
internal sealed partial class DetectionScreen
{
	/// <summary>
	/// The header names the email; the footer says whether its setup is
	/// finished, which is the one thing about it worth reading. An unfinished
	/// email resumes; a finished one takes another bank.
	/// </summary>
	private View Mailbox(ConnectedMailboxResponse mailbox)
	{
		var direct = mailbox.Method == MailboxMethod.Direct;
		var unfinished = !direct && mailbox.State == EmailConnectionState.Pending;
		var banks = model.Sources.Where(source => source.ConnectedMailboxId == mailbox.Id).ToList();

		return Rows.Group(
			direct ? $"{mailbox.Address} · {Strings.Web("email.direct")}" : mailbox.Address,
			unfinished ? Strings.Web("email.unfinished")
				: banks.Count == 0 ? Strings.Web("email.noBanks")
				: null,
			[
				.. banks.Select(source => Row(source, mailbox)),
				unfinished
					? Rows.Action(
						$"{Strings.Web("email.resume")} →",
						() => _ = OpenConnectAsync(mailbox.Id)
					)
					: Rows.Action(
						$"+ {Strings.Web("email.addBank")}",
						() => _ = OpenConnectAsync(mailbox.Id, adding: true)
					),
				Rows.Action(
					Strings.Web(direct ? "email.disconnect" : "email.remove"),
					() => _ = RemoveAsync(mailbox),
					destructive: true
				),
			]
		);
	}

	/// <summary>
	/// A direct connection is revoked at Google; a forwarding one is removed
	/// with its banks and inbox, and the owner reminded that the forwarding and
	/// filter in their own mail are theirs to delete.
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
