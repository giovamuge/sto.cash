using StoCash.Domain.Notifications;

namespace StoCash.Domain.Mailboxes;

/// <summary>
/// Switching between the two ways notifications arrive. A direct connection is
/// proven by the login it took to create it, so it is connected at once; there
/// is no forwarding hop left to verify.
/// </summary>
public sealed partial class ConnectedMailbox
{
	public MailboxMethod Method { get; private set; }

	public void ConnectDirect(DateTimeOffset now)
	{
		Method = MailboxMethod.Direct;
		State = EmailConnectionState.Pending;
		MarkConnected(now);
	}

	/// <summary>
	/// Back to forwarding, disconnected: the credential is gone, and until a
	/// filter proves otherwise nothing reaches StoCash from this inbox.
	/// </summary>
	public void DisconnectDirect()
	{
		Method = MailboxMethod.Forwarding;
		State = EmailConnectionState.Disconnected;
	}
}
