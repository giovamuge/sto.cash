using StoCash.Domain.Identity;

namespace StoCash.Application.Identity;

/// <summary>
/// Which account an identity seen for the first time lands on: the one that
/// already holds its address, or a new one — and when the holder may not be
/// joined at all.
/// </summary>
public sealed partial class ExternalSignInService
{
	/// <summary>
	/// The account that holds this identity's address without ever having
	/// proven it, when the provider has: registered with a password by someone
	/// who never followed the verification link. Signing up with a stranger's
	/// address and waiting for them to arrive through Google is a takeover —
	/// the password, the sessions and the API keys would all outlive the
	/// link — so such an account is not adopted. A guest is not one: it holds
	/// no credential, only what was addressed to it.
	/// </summary>
	public async Task<Guid?> FindUnprovenHolderAsync(
		ExternalIdentity identity,
		CancellationToken cancellationToken = default
	)
	{
		if (
			!identity.EmailVerified
			|| await externalLogins.FindAsync(
				identity.Provider,
				identity.Subject,
				cancellationToken
			)
				is not null
		)
		{
			return null;
		}

		var holder = await users.FindByEmailAsync(identity.Email, cancellationToken);
		return holder is { IsGuest: false, IsEmailVerified: false } ? holder.Id : null;
	}

	private async Task<User?> LinkOrCreateAsync(
		ExternalIdentity identity,
		DateTimeOffset now,
		CancellationToken cancellationToken
	)
	{
		var byEmail = await users.FindByEmailAsync(identity.Email, cancellationToken);

		if (byEmail is not null)
		{
			// Anyone can put someone else's address on an unverified profile,
			// so without the provider vouching for it this is a takeover
			// attempt, not a sign-in.
			if (!identity.EmailVerified)
			{
				return null;
			}

			await AdoptExistingAccountAsync(byEmail, identity, now, cancellationToken);
			await LinkAsync(byEmail.Id, identity, now, cancellationToken);
			return byEmail;
		}

		var created = User.RegisterExternal(identity, now);
		await users.AddAsync(created, cancellationToken);
		await LinkAsync(created.Id, identity, now, cancellationToken);
		return created;
	}

	/// <summary>
	/// Brings an account the provider just vouched for up to date: a guest
	/// becomes registered, and an address the provider verified counts as
	/// proven here too.
	/// </summary>
	private async Task AdoptExistingAccountAsync(
		User user,
		ExternalIdentity identity,
		DateTimeOffset now,
		CancellationToken cancellationToken
	)
	{
		var promoted = user.TryPromoteToRegistered(identity.DisplayName, null, now);
		var verified = user.TryVerifyEmail(user.Email, now);

		if (promoted || verified)
		{
			await users.UpdateAsync(user, cancellationToken);
		}
	}

	private Task LinkAsync(
		Guid userId,
		ExternalIdentity identity,
		DateTimeOffset now,
		CancellationToken cancellationToken
	) => externalLogins.AddAsync(ExternalLogin.Link(userId, identity, now), cancellationToken);
}
