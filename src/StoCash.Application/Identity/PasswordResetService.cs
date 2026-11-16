using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Domain.Identity;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Application.Identity;

/// <summary>
/// "I forgot my password": a link to the account's own address, and the new
/// password chosen by whoever opens it.
///
/// A reset is treated as the account changing hands back to its owner, so
/// everything the old password could have reached ends with it — every
/// session and every API key. It does not prove the address for an account
/// that never verified it: that stays the verification link's job.
/// </summary>
public sealed class PasswordResetService(
	UserStore users,
	PasswordResetTokenStore resets,
	UserSessionStore sessions,
	ApiClientStore apiClients,
	PasswordResetLinkSender linkSender,
	TimeProvider timeProvider,
	IOptions<AuthOptions> options
)
{
	/// <summary>
	/// Sends a link if the address belongs to an account that can sign in.
	/// Says nothing either way: whether an address is registered is not the
	/// caller's to learn. An account that only ever signed in through a
	/// provider gets one too — this is how it gains a password.
	/// </summary>
	public async Task RequestAsync(string email, CancellationToken cancellationToken = default)
	{
		var user = await users.FindByEmailAsync(email ?? string.Empty, cancellationToken);
		if (user is null || user.IsGuest)
		{
			return;
		}

		var now = timeProvider.GetUtcNow();
		await resets.ConsumeOutstandingForUserAsync(user.Id, now, cancellationToken);

		var issued = PasswordResetToken.Issue(user.Id, now, options.Value.PasswordResetLifetime);
		await resets.AddAsync(issued.Reset, cancellationToken);
		await linkSender.SendAsync(user.Email, issued.Token, cancellationToken);
	}

	public async Task<PasswordResetResult> ResetAsync(
		string token,
		string newPassword,
		CancellationToken cancellationToken = default
	)
	{
		if (!CredentialToken.TryHash(token, out var tokenHash))
		{
			return PasswordResetResult.InvalidOrExpired;
		}

		var reset = await resets.FindByTokenHashAsync(tokenHash, cancellationToken);
		var now = timeProvider.GetUtcNow();
		if (reset is null || !reset.IsRedeemable(now))
		{
			return PasswordResetResult.InvalidOrExpired;
		}

		// Judged before the link is spent, so a too-short password costs a
		// second try and not a second email.
		if (!UserRegistrationService.IsAcceptablePassword(newPassword))
		{
			return PasswordResetResult.PasswordTooWeak;
		}

		var user = await users.FindByIdAsync(reset.UserId, cancellationToken);
		if (user is null || user.IsGuest)
		{
			return PasswordResetResult.InvalidOrExpired;
		}

		// Of two submissions at once, only the first spends the link.
		reset.TryConsume(now);
		if (!await resets.ConsumeAsync(reset, cancellationToken))
		{
			return PasswordResetResult.InvalidOrExpired;
		}

		user.SetPassword(PasswordHasher.Hash(newPassword));
		await users.UpdateAsync(user, cancellationToken);

		await sessions.RevokeAllForUserAsync(user.Id, now, cancellationToken);
		await apiClients.RevokeAllForOwnerAsync(user.Id, now, cancellationToken);
		return PasswordResetResult.Reset;
	}
}
