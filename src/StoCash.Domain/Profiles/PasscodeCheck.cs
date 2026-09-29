namespace StoCash.Domain.Profiles;

/// <summary>The three answers to a typed security code.</summary>
public enum PasscodeCheck
{
	Accepted,
	Rejected,

	/// <summary>Too many wrong answers; no code is checked until the lockout ends.</summary>
	LockedOut,
}
