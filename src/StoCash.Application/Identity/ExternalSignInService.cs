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
			return ExternalSignInOutcome.Failed(ExternalSignInResult.UnprovenAccountCollision);
		}

		var user = existingLink is not null
			? await SignInExistingLinkAsync(existingLink, identity, now, cancellationToken)
			: await LinkOrCreateAsync(identity, now, cancellationToken);

		if (user is null)
		{
			return ExternalSignInOutcome.Failed(
				existingLink is not null
					? ExternalSignInResult.ProviderRejected
					: ExternalSignInResult.UnverifiedEmailCollision
			);
		}

		var issued = UserSession.Issue(
			user.Id,
			now,
			options.Value.SessionIdleLifetime,
			options.Value.SessionAbsoluteLifetime
		);

		await sessions.AddAsync(issued.Session, cancellationToken);
		return ExternalSignInOutcome.Success(issued.Token, user, returnUrl);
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
