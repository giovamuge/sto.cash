namespace StoCash.Domain.Identity;

/// <summary>What an authorization attempt was started for.</summary>
public enum OAuthPurpose
{
	SignIn = 0,

	/// <summary>Read-only access to the user's own mailbox (Gmail API).</summary>
	MailboxAccess = 1,
}
