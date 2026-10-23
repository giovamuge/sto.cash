using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>One mailbox's group, and leaving a direct connection.</summary>
internal sealed partial class DetectionScreen
{
	/// <summary>
	/// The header says how mail arrives; the footer whether it still does,
	/// which is the one thing about a mailbox worth reading.
	/// </summary>
	private View Mailbox(ConnectedMailboxResponse mailbox)
	{
		var direct = mailbox.Method == MailboxMethod.Direct;
		var paused =
			direct && model.Direct.TryGetValue(mailbox.Id, out var status) && status.Paused;
		var footer =
			paused ? Strings.Web("banks.direct.paused")
			: direct ? Strings.Web("banks.direct.healthy")
			: mailbox.State == EmailConnectionState.Disconnected
				? Strings.Web("banks.direct.reconnectHint")
			: null;
		var method = Typography.Sentence(
			Strings.Web(direct ? "banks.direct.badge" : "banks.forwarding.badge")
		);

		return Rows.Group(
			$"{method} · {mailbox.Address}",
			footer,
			[
				.. model
					.Sources.Where(source => source.ConnectedMailboxId == mailbox.Id)
					.Select(Row),
				direct
					? Rows.Action(
						Strings.Web("banks.direct.disconnect"),
						() => _ = DisconnectAsync(mailbox.Id),
						destructive: true
					)
					: null,
			]
		);
	}

	private async Task DisconnectAsync(Guid mailboxId)
	{
		var disconnect = Strings.Web("banks.direct.disconnect");
		var choice = await DisplayActionSheetAsync(
			Strings.Web("banks.direct.disconnectConfirm"),
			Strings.Web("common.cancel"),
			disconnect
		);
		if (choice != disconnect)
		{
			return;
		}

		await model.DisconnectAsync(mailboxId);
		Render();
	}
}
