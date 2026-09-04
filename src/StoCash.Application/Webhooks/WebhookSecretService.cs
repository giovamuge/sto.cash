using StoCash.Domain.Identity;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Application.Webhooks;

/// <summary>
/// Issuing, rotating and reading back the key an account's callbacks are
/// signed with.
///
/// Issue and rotate are the same operation: there is nothing to revoke a
/// signing key against, so replacing it is how a leaked one is dealt with, and
/// the previous key stops working the moment the new one is stored.
/// </summary>
public sealed class WebhookSecretService(UserStore users, TimeProvider timeProvider)
{
	/// <summary>
	/// Mints a key for this account and returns the only copy the caller is
	/// shown. Returns null when the account does not exist.
	/// </summary>
	public async Task<string?> RotateAsync(
		Guid ownerUserId,
		CancellationToken cancellationToken = default
	)
	{
		var user = await users.FindByIdAsync(ownerUserId, cancellationToken);
		if (user is null)
		{
			return null;
		}

		var secret = user.RotateWebhookSecret(timeProvider.GetUtcNow());
		await users.UpdateAsync(user, cancellationToken);

		return secret;
	}

	/// <summary>
	/// The signing key itself, for the delivery path. Null when the account
	/// never issued one, in which case the callback goes out unsigned rather
	/// than not at all.
	/// </summary>
	public async Task<string?> FindSecretAsync(
		Guid ownerUserId,
		CancellationToken cancellationToken = default
	) => (await users.FindByIdAsync(ownerUserId, cancellationToken))?.WebhookSecret;

	public Task<User?> FindAsync(Guid ownerUserId, CancellationToken cancellationToken = default) =>
		users.FindByIdAsync(ownerUserId, cancellationToken);
}
