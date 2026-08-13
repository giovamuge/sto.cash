using StoCash.Domain.Internal;
using StoCash.Domain.Webhooks;

namespace StoCash.Domain.Identity;

/// <summary>
/// Every change a user account can undergo after it exists. Split from the
/// entity's identity and creation rules so the two paths that grant sign-in
/// ability — promoting a guest, and adding a password to an external-only
/// account — can be read together, since they are the ones with security
/// consequences.
/// </summary>
public sealed partial class User
{
	/// <summary>
	/// Turns a guest into a registered user, in place, keeping their id and
	/// everything already attributed to them. <paramref name="passwordHash"/>
	/// is null when the promotion came from an external provider.
	///
	/// Returns false if they were already registered: the caller is looking at
	/// a real account and must treat it as a sign-in, not a sign-up. Reporting
	/// that as a value keeps "this email is already taken" out of the exception
	/// path, where it would be indistinguishable from a fault.
	/// </summary>
	public bool TryPromoteToRegistered(
		string? displayName,
		string? passwordHash,
		DateTimeOffset now
	)
	{
		if (!IsGuest)
		{
			return false;
		}

		DisplayName = TextNormalization.TrimToNull(displayName);
		PasswordHash = TextNormalization.TrimToNull(passwordHash);
		RegisteredAt = now;
		return true;
	}

	/// <summary>
	/// Sets or replaces the password. Also the path by which an external-only
	/// account gains one, so it must not require an existing password.
	/// </summary>
	public void SetPassword(string passwordHash)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

		PasswordHash = passwordHash;
	}

	public void Rename(string? displayName) =>
		DisplayName = TextNormalization.TrimToNull(displayName);

	/// <summary>
	/// Sets, replaces or clears the callback URL new payments inherit. Passing
	/// null or blank clears it, which is the only way to stop callbacks without
	/// deleting the account.
	///
	/// Syntax is validated here so a malformed URL is refused at the point it is
	/// entered rather than at the first payment that tries to use it. Whether
	/// the host is one StoCash will actually call remains the application
	/// layer's decision, since that depends on the deployment.
	/// </summary>
	public void SetDefaultCallbackUrl(string? url)
	{
		var trimmed = TextNormalization.TrimToNull(url);

		DefaultCallbackUrl = trimmed is null ? null : WebhookUrl.Normalize(trimmed, nameof(url));
	}

	/// <summary>
	/// Records that possession of an address was proven.
	/// <paramref name="verifiedEmail"/> is the address the redeemed token was
	/// issued for, and it must still be the account's own: a link issued for
	/// an old address proves nothing about the current one, so a mismatch is
	/// refused rather than silently accepted.
	///
	/// Returns false when the address does not match or was already verified,
	/// so a replayed link cannot move the timestamp forward.
	/// </summary>
	public bool TryVerifyEmail(string verifiedEmail, DateTimeOffset now)
	{
		if (IsEmailVerified)
		{
			return false;
		}

		if (!string.Equals(Email, verifiedEmail, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}

		EmailVerifiedAt = now;
		return true;
	}
}
