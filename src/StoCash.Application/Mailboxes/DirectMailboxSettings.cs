namespace StoCash.Application.Mailboxes;

/// <summary>
/// Where and how to log in to a directly connected inbox. Carries the password
/// in the clear, so it lives only for the length of one connection and is
/// never logged — its ToString omits it.
/// </summary>
public sealed record DirectMailboxSettings(
	string Host,
	int Port,
	bool UseSsl,
	string Username,
	string Password
)
{
	public override string ToString() => $"{Username}@{Host}:{Port}";
}

public enum MailboxTestResult
{
	Connected,

	/// <summary>The server answered and refused the login — a wrong or revoked app password.</summary>
	AuthenticationFailed,

	/// <summary>No usable answer: wrong host, blocked port, IMAP turned off.</summary>
	Unreachable,
}
