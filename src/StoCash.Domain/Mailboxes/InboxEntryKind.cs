namespace StoCash.Domain.Mailboxes;

/// <summary>What an inbox entry was, as far as ingestion got with it.</summary>
public enum InboxEntryKind
{
	/// <summary>
	/// A mail provider talking about the mailbox — Google's forwarding
	/// confirmation. The only kind whose body is kept, because the owner needs
	/// its link and code, and the only kind not written by a bank.
	/// </summary>
	ProviderMessage,

	/// <summary>The forwarding self-test StoCash sent, back through the filter.</summary>
	VerificationProbe,

	/// <summary>Read as a payment notification; the outcome says what reconciliation did.</summary>
	Notification,

	/// <summary>Attributed to this mailbox, but nothing payment-shaped was in it.</summary>
	Unreadable,
}
