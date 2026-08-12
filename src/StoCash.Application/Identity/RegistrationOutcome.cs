using StoCash.Domain.Identity;

namespace StoCash.Application.Identity;

/// <summary>
/// What happened to a sign-up attempt. A taken address and a weak password are
/// both ordinary outcomes a caller must handle, not faults, so they are values.
/// </summary>
public sealed record RegistrationOutcome(RegistrationResult Result, User? User)
{
	public static RegistrationOutcome Registered(User user) =>
		new(RegistrationResult.Registered, user);

	public static RegistrationOutcome AlreadyRegistered() =>
		new(RegistrationResult.AlreadyRegistered, null);

	public static RegistrationOutcome PasswordTooWeak() =>
		new(RegistrationResult.PasswordTooWeak, null);
}
