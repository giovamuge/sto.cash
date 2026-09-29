namespace StoCash.Domain.Mailboxes;

/// <summary>How a connected mailbox's notifications reach StoCash. Stored by number.</summary>
public enum MailboxMethod
{
	/// <summary>
	/// The owner's own filter forwards matching mail to the mailbox's ingest
	/// address. StoCash never holds a credential for their inbox.
	/// </summary>
	Forwarding = 0,

	/// <summary>
	/// The owner gave StoCash an app password, and StoCash reads matching mail
	/// straight from their inbox, read-only. Opt-in, and the credential is
	/// encrypted at rest (<see cref="MailboxCredential"/>).
	/// </summary>
	Direct = 1,
}
