namespace StoCash.Application.Identity;

public enum RegistrationResult
{
	/// <summary>A new account, or a guest that has just become one.</summary>
	Registered = 0,

	/// <summary>
	/// The address already belongs to an account that can sign in. Note that
	/// reporting this to the caller confirms the address exists; an endpoint
	/// that cares about account enumeration should mask it behind the same
	/// "check your inbox" response as success.
	/// </summary>
	AlreadyRegistered = 1,

	PasswordTooWeak = 2,
}
