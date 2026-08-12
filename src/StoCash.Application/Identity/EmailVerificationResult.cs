namespace StoCash.Application.Identity;

public enum EmailVerificationResult
{
	Verified = 0,

	/// <summary>
	/// Unknown, already spent, or expired. The three are not distinguished:
	/// the token is a credential, and saying which way it failed tells whoever
	/// presented it something they should not learn.
	/// </summary>
	InvalidOrExpired = 1,

	/// <summary>The address on the token is no longer the account's own.</summary>
	AddressChanged = 2,
}
