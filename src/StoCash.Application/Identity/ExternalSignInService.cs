using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Domain.Identity;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Application.Identity;

/// <summary>
/// Turns a provider's assertion about someone into a StoCash session, creating
/// or linking the account as needed.
///
/// The three paths, in the order they are tried:
///
/// 1. The (provider, subject) pair is already linked — sign that account in.
///    The address is irrelevant here, which is what lets a user change their
///    email at Google without losing their StoCash account.
/// 2. The address belongs to an existing account — link to it, but only if
///    the provider states it verified the address.
/// 3. Nobody holds that address — create a new account and link it.
/// </summary>
public sealed partial class ExternalSignInService(
	UserStore users,
	ExternalLoginStore externalLogins,
	UserSessionStore sessions,
	TimeProvider timeProvider,
	IOptions<AuthOptions> options
)
{
	public async Task<ExternalSignInOutcome> SignInAsync(
		ExternalIdentity identity,
		string? returnUrl,
		CancellationToken cancellationToken = default
	)
	{
		var (result, user) = await AuthenticateAsync(identity, cancellationToken);
		if (user is null)
		{
			return ExternalSignInOutcome.Failed(result);
		}

		var token = await StartSessionAsync(user.Id, cancellationToken);
		return ExternalSignInOutcome.Success(token, user, returnUrl);
	}

	/// <summary>
	/// The account the identity signs in to, linked or created as needed, but
	/// no session yet: the phone app collects its session later, through a
	/// handoff (<see cref="AppSignInService"/>).
	/// </summary>
	public async Task<(ExternalSignInResult Result, User? User)> AuthenticateAsync(
		ExternalIdentity identity,
		CancellationToken cancellationToken = default
	)
	{
		var now = timeProvider.GetUtcNow();

		var existingLink = await externalLogins.FindAsync(
			identity.Provider,
			identity.Subject,
			cancellationToken
		);

		if (
			existingLink is null
			&& await FindUnprovenHolderAsync(identity, cancellationToken) is not null
		)
		{
			return (ExternalSignInResult.UnprovenAccountCollision, null);
		}

		var user = existingLink is not null
			? await SignInExistingLinkAsync(existingLink, identity, now, cancellationToken)
			: await LinkOrCreateAsync(identity, now, cancellationToken);

		return user is not null
			? (ExternalSignInResult.Success, user)
			: (
				existingLink is not null
					? ExternalSignInResult.ProviderRejected
					: ExternalSignInResult.UnverifiedEmailCollision,
				null
			);
	}

	/// <summary>A new session for the account; the clear-text token is returned once.</summary>
	public async Task<string> StartSessionAsync(
		Guid userId,
		CancellationToken cancellationToken = default
	)
	{
		var issued = UserSession.Issue(
			userId,
			timeProvider.GetUtcNow(),
			options.Value.SessionIdleLifetime,
			options.Value.SessionAbsoluteLifetime
		);

		await sessions.AddAsync(issued.Session, cancellationToken);
		return issued.Token;
	}

	private async Task<User?> SignInExistingLinkAsync(
		ExternalLogin link,
		ExternalIdentity identity,
		DateTimeOffset now,
		CancellationToken cancellationToken
	)
	{
		link.RecordLogin(identity, now);
		await externalLogins.UpdateAsync(link, cancellationToken);

		return await users.FindByIdAsync(link.UserId, cancellationToken);
	}
}
