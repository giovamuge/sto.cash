namespace StoCash.Application.Identity;

public enum PasswordResetResult
{
	/// <summary>The password changed; every session and API key of the account ended.</summary>
	Reset = 0,

	/// <summary>Unknown, already used or expired — not told apart, like a verification link.</summary>
	InvalidOrExpired = 1,

	/// <summary>The link is still good; the password offered with it was not.</summary>
	PasswordTooWeak = 2,
}
