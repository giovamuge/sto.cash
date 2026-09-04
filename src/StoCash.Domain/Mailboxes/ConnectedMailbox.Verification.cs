using StoCash.Domain.Notifications;

namespace StoCash.Domain.Mailboxes;

/// <summary>
/// Whether a connected mailbox has been proven to reach StoCash, and the one
/// repair door the ingest address needs.
///
/// Split from the state in <c>ConnectedMailbox.cs</c> for the same reason
/// NotificationSource is: how a mailbox is described is configuration the owner
/// types, while what is here decides whether that configuration is trusted.
/// </summary>
public sealed partial class ConnectedMailbox
{
	/// <summary>
	/// Returns whether this actually changed anything, so a caller replaying
	/// the same evidence does not write a row for nothing.
	/// </summary>
	public bool MarkConnected(DateTimeOffset now)
	{
		if (State == EmailConnectionState.Connected)
		{
			return false;
		}

		State = EmailConnectionState.Connected;
		VerifiedAt = now;
		return true;
	}

	public bool MarkDisconnected()
	{
		if (State == EmailConnectionState.Disconnected)
		{
			return false;
		}

		State = EmailConnectionState.Disconnected;
		return true;
	}

	/// <summary>
	/// Derives the ingest local part for a mailbox that predates it: the rows
	/// the migration built from the old per-source MailboxAddress, where the
	/// server key was not available to SQL and the column was left empty.
	///
	/// A no-op once the local part is set, so the backfill that calls this is
	/// safe to run on every start and stops doing anything after the first.
	/// </summary>
	public bool TryDeriveIngestLocalPart(ReadOnlySpan<byte> serverKey)
	{
		if (IngestLocalPart.Length > 0)
		{
			return false;
		}

		IngestLocalPart = IngestAddress.LocalPartFor(Id, serverKey);
		return true;
	}
}
