using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Domain.Identity;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Application.Identity;

/// <summary>
/// Exchanges an address and password for a session, and ends sessions again.
/// </summary>
public sealed class UserSignInService(
	UserStore users,
	UserSessionStore sessions,
	TimeProvider timeProvider,
	IOptions<AuthOptions> options
)
{
	/// <summary>
	/// Verified against when no account matches, so a request for an unknown
	/// address costs the same ~100ms as one for a real account. Without it the
	/// response time alone reveals which addresses are registered.
	///
	/// Computed once per process, on first use.
	/// </summary>
	private static readonly Lazy<string> TimingEqualizerHash = new(() =>
		PasswordHasher.Hash("stocash-timing-equalizer")
	);

	public async Task<SignInOutcome> SignInAsync(
		string email,
		string password,
		CancellationToken cancellationToken = default
	)
	{
		var user = await users.FindByEmailAsync(email ?? string.Empty, cancellationToken);

		// A guest and an external-only account both hold no password. They
		// still have to pay the hashing cost, or their absence is measurable.
		var storedHash = user?.PasswordHash ?? TimingEqualizerHash.Value;
		var verification = PasswordHasher.Verify(password ?? string.Empty, storedHash);

		if (user is null || !user.CanSignInWithPassword)
		{
			return SignInOutcome.InvalidCredentials();
		}

		if (verification == PasswordVerificationResult.Failed)
		{
			return SignInOutcome.InvalidCredentials();
		}

		var now = timeProvider.GetUtcNow();

		if (verification == PasswordVerificationResult.SuccessRehashNeeded)
		{
			user.SetPassword(PasswordHasher.Hash(password!));
			await users.UpdateAsync(user, cancellationToken);
		}

		var issued = UserSession.Issue(
			user.Id,
			now,
			options.Value.SessionIdleLifetime,
			options.Value.SessionAbsoluteLifetime
		);

		await sessions.AddAsync(issued.Session, cancellationToken);
		return SignInOutcome.Success(issued.Token, user);
	}

	/// <summary>Ends the session behind a presented token.</summary>
	public async Task SignOutAsync(string token, CancellationToken cancellationToken = default)
	{
		if (!CredentialToken.TryHash(token, out var tokenHash))
		{
			return;
		}

		var session = await sessions.FindByTokenHashAsync(tokenHash, cancellationToken);
		if (session is null || !session.Revoke(timeProvider.GetUtcNow()))
		{
			return;
		}

		await sessions.UpdateAsync(session, cancellationToken);
	}

	/// <summary>
	/// Ends every session an account holds. What a password change and a
	/// "sign out everywhere" both need.
	/// </summary>
	public Task<int> SignOutEverywhereAsync(
		Guid userId,
		CancellationToken cancellationToken = default
	) => sessions.RevokeAllForUserAsync(userId, timeProvider.GetUtcNow(), cancellationToken);
}
