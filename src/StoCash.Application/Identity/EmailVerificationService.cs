using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Domain.Identity;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Application.Identity;

/// <summary>
/// Issues and redeems the links that prove an address belongs to its account.
/// </summary>
public sealed class EmailVerificationService(
	UserStore users,
	EmailVerificationTokenStore verifications,
	VerificationLinkSender linkSender,
	TimeProvider timeProvider,
	IOptions<AuthOptions> options
)
{
	/// <summary>
	/// Issues a fresh link and retires any still outstanding, so an old email
	/// left in an inbox stops being a working key to the account.
	/// </summary>
	public async Task IssueAsync(User user, CancellationToken cancellationToken = default)
	{
		var now = timeProvider.GetUtcNow();
		await verifications.ConsumeOutstandingForUserAsync(user.Id, now, cancellationToken);

		var issued = EmailVerificationToken.Issue(
			user.Id,
			user.Email,
			now,
			options.Value.EmailVerificationLifetime
		);

		await verifications.AddAsync(issued.Verification, cancellationToken);
		await linkSender.SendAsync(user.Email, issued.Token, cancellationToken);
	}

	/// <summary>
	/// Sends another link, if the address belongs to an account that still
	/// needs one. Returns nothing either way: telling the caller whether the
	/// address exists would make this an account-enumeration endpoint.
	/// </summary>
	public async Task ResendAsync(string email, CancellationToken cancellationToken = default)
	{
		var user = await users.FindByEmailAsync(email, cancellationToken);
		if (user is null || user.IsGuest || user.IsEmailVerified)
		{
			return;
		}

		await IssueAsync(user, cancellationToken);
	}

	public async Task<EmailVerificationResult> RedeemAsync(
		string token,
		CancellationToken cancellationToken = default
	)
	{
		if (!CredentialToken.TryHash(token, out var tokenHash))
		{
			return EmailVerificationResult.InvalidOrExpired;
		}

		var verification = await verifications.FindByTokenHashAsync(tokenHash, cancellationToken);
		var now = timeProvider.GetUtcNow();

		if (verification is null || !verification.TryConsume(now))
		{
			return EmailVerificationResult.InvalidOrExpired;
		}

		var user = await users.FindByIdAsync(verification.UserId, cancellationToken);
		if (user is null)
		{
			return EmailVerificationResult.InvalidOrExpired;
		}

		// Spend the token regardless of what happens next: a link that failed
		// to verify must not stay usable for a later attempt. Of two clicks
		// at once, only the first spends it.
		if (!await verifications.ConsumeAsync(verification, cancellationToken))
		{
			return EmailVerificationResult.InvalidOrExpired;
		}

		if (!user.TryVerifyEmail(verification.Email, now))
		{
			// Either the address moved on since the link was sent, or it was
			// already proven — neither is worth a second link.
			return user.IsEmailVerified
				? EmailVerificationResult.Verified
				: EmailVerificationResult.AddressChanged;
		}

		await users.UpdateAsync(user, cancellationToken);
		return EmailVerificationResult.Verified;
	}
}
