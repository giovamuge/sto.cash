namespace StoCash.Application.Mailboxes;

/// <summary>What removing a mailbox came to.</summary>
public enum MailboxRemoval
{
	Removed,
	NotFound,

	/// <summary>Disconnect it instead, so the grant is revoked at Google.</summary>
	DirectConnection,
}
