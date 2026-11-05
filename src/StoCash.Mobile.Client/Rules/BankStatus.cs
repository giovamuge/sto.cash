using StoCash.Domain.Notifications;
using StoCash.Mobile.Client.Contracts;

namespace StoCash.Mobile.Client.Rules;

/// <summary>
/// What an account's link to its email amounts to — the web console's
/// lib/mailboxes/bank-status.ts. "Receiving" only once the bank's own mail has
/// come through: the probe proved the forwarding and the filter's test marker,
/// not that the filter catches this bank's sender.
/// </summary>
public enum BankStatus
{
	Setup,
	Waiting,
	Receiving,
	Disconnected,
}

public static class BankStatuses
{
	public static BankStatus Of(
		NotificationSourceResponse source,
		ConnectedMailboxResponse? mailbox
	) =>
		mailbox?.State == EmailConnectionState.Disconnected ? BankStatus.Disconnected
		: source.State != EmailConnectionState.Connected ? BankStatus.Setup
		: source.FirstNotificationAt is null ? BankStatus.Waiting
		: BankStatus.Receiving;

	/// <summary>
	/// How the account's detection stands, or null when nothing watches it —
	/// the console's payout-methods summarize. Several accounts at one bank
	/// share a source, and so share its status.
	/// </summary>
	public static BankStatus? For(
		PayoutAccountResponse account,
		IReadOnlyList<NotificationSourceResponse> sources,
		IReadOnlyList<ConnectedMailboxResponse> mailboxes
	)
	{
		var source = sources.FirstOrDefault(candidate =>
			candidate.Id == account.NotificationSourceId
		);
		return source is null
			? null
			: Of(
				source,
				mailboxes.FirstOrDefault(mailbox => mailbox.Id == source.ConnectedMailboxId)
			);
	}

	/// <summary>The message key's last segment, as the console names it.</summary>
	public static string Key(BankStatus status) =>
		status switch
		{
			BankStatus.Setup => "setup",
			BankStatus.Waiting => "waiting",
			BankStatus.Receiving => "receiving",
			_ => "disconnected",
		};
}
