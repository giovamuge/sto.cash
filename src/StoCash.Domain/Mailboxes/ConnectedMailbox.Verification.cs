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

	/// <summary>
	/// Records Google's forwarding confirmation, so the code can be shown to
	/// the person who has to paste it back into Gmail.
	///
	/// This is the step that made a shared ingest address unworkable: Google
	/// sends the code to the destination, and with one address for everybody
	/// there was no way to tell whose setup it belonged to. Per mailbox, there
	/// is.
	///
	/// Returns false when a confirmation is already recorded — a resend
	/// carries the same code, and overwriting it with a later message is how a
	/// stale one would replace the code the user is mid-way through pasting.
	/// </summary>
	public bool TryRecordForwardingConfirmation(string code, string? url, DateTimeOffset now)
	{
		if (string.IsNullOrWhiteSpace(code) || ForwardingConfirmationCode is not null)
		{
			return false;
		}

		ForwardingConfirmationCode = code;
		ForwardingConfirmationUrl = string.IsNullOrWhiteSpace(url) ? null : url;
		ForwardingConfirmationAt = now;
		return true;
	}

	/// <summary>
	/// Whether this mailbox has been waiting long enough that something is
	/// probably wrong on the other side rather than merely slow.
	///
	/// The case worth naming is a Workspace tenant that blocks external
	/// forwarding outright: the confirmation is never delivered, nothing
	/// fails, and the mailbox would otherwise sit Pending for ever with no
	/// explanation.
	/// </summary>
	public bool IsForwardingConfirmationOverdue(DateTimeOffset now, TimeSpan threshold) =>
		State == EmailConnectionState.Pending
		&& ForwardingConfirmationCode is null
		&& now - CreatedAt > threshold;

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
