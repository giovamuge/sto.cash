using StoCash.Application.Validation;
using StoCash.Domain.Identity;
using StoCash.Infrastructure.Persistence;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Application.Identity;

/// <summary>
/// Turns an address and a password into an account.
///
/// An address that already exists as a guest — someone was added to a shared
/// expense before they ever signed up — is promoted in place rather than
/// rejected or duplicated. That is the whole point of guests and registered
/// users sharing a table: everything already owed to or by that address stays
/// attached, because the id never changes.
/// </summary>
public sealed class UserRegistrationService(
	UserStore users,
	EmailVerificationService emailVerification,
	TimeProvider timeProvider
)
{
	/// <summary>
	/// NIST's guidance: a length floor and nothing else. Composition rules
	/// ("one uppercase, one digit") measurably push people toward weaker,
	/// more predictable passwords.
	/// </summary>
	private const int MinimumPasswordLength = 8;

	/// <summary>
	/// The ceiling is not a strength rule: hashing is linear in the input, and
	/// nobody's passphrase is a kilobyte long.
	/// </summary>
	private const int MaximumPasswordLength = 1024;

	/// <summary>The one password rule, shared by sign-up and reset.</summary>
	public static bool IsAcceptablePassword(string? password) =>
		!string.IsNullOrWhiteSpace(password)
		&& password.Length is >= MinimumPasswordLength and <= MaximumPasswordLength;

	/// <summary>The same, with input a domain guard refuses returned as a result instead of thrown.</summary>
	public Task<Validated<RegistrationOutcome>> TryRegisterAsync(
		string email,
		string password,
		string? displayName,
		CancellationToken cancellationToken = default
	) => Validated.RunAsync(() => RegisterAsync(email, password, displayName, cancellationToken));

	public async Task<RegistrationOutcome> RegisterAsync(
		string email,
		string password,
		string? displayName,
		CancellationToken cancellationToken = default
	)
	{
		if (!IsAcceptablePassword(password))
		{
			return RegistrationOutcome.PasswordTooWeak();
		}

		var normalizedEmail = EmailAddress.Normalize(email, nameof(email));
		var now = timeProvider.GetUtcNow();
		var passwordHash = PasswordHasher.Hash(password);

		var existing = await users.FindByEmailAsync(normalizedEmail, cancellationToken);
		User user;

		if (existing is null)
		{
			user = User.Register(normalizedEmail, displayName, passwordHash, now);
			try
			{
				await users.AddAsync(user, cancellationToken);
			}
			catch (Exception ex) when (ex.IsUniqueViolation())
			{
				// The same address registered a moment earlier, by another
				// request: the answer the check above would have given.
				return RegistrationOutcome.AlreadyRegistered();
			}
		}
		else if (existing.TryPromoteToRegistered(displayName, passwordHash, now))
		{
			user = existing;
			await users.UpdateAsync(user, cancellationToken);
		}
		else
		{
			return RegistrationOutcome.AlreadyRegistered();
		}

		await emailVerification.IssueAsync(user, cancellationToken);
		return RegistrationOutcome.Registered(user);
	}
}
