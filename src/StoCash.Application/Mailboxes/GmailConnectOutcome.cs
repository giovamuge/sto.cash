namespace StoCash.Application.Mailboxes;

public enum GmailConnectStatus
{
	Connected,

	/// <summary>Unknown, spent, expired, or issued for something else: the shape of a forgery.</summary>
	InvalidState,

	/// <summary>Google refused the exchange.</summary>
	Rejected,

	/// <summary>The owner signed in but unticked read access to Gmail.</summary>
	ScopeNotGranted,

	/// <summary>No Google client or no encryption key in this deployment.</summary>
	NotConfigured,

	/// <summary>A new mailbox the account's plan has no room for; the grant was handed back.</summary>
	PlanLimit,
}

/// <param name="ReturnUrl">
/// Where the console sends the owner afterwards — site-relative, checked when
/// the flow started, so the callback cannot become an open redirect.
/// </param>
public sealed record GmailConnectOutcome(
	GmailConnectStatus Status,
	string? ReturnUrl = null,
	Guid? MailboxId = null
);
