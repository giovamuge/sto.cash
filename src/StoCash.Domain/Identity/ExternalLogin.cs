namespace StoCash.Domain.Identity;

/// <summary>
/// A link between a StoCash user and their account at an external provider.
/// One user may hold several, so signing in with Google and later with GitHub
/// lands on the same account rather than silently creating a second one.
///
/// The pair (<see cref="Provider"/>, <see cref="Subject"/>) is the identity,
/// and it is unique. The email address is deliberately not part of it: Google
/// and GitHub both let a user change their address, and Apple's "Hide My
/// Email" issues a per-application relay address that is stable but is not the
/// person's real one. Keying on the address would break the link the day it
/// changes.
/// </summary>
public sealed class ExternalLogin
{
	public Guid Id { get; private set; }
	public Guid UserId { get; private set; }
	public AuthProvider Provider { get; private set; }

	/// <summary>The provider's own stable identifier for the account.</summary>
	public string Subject { get; private set; } = string.Empty;

	/// <summary>
	/// The address this provider reported at link time, kept for display and
	/// support only. It is never the matching key — see the type remarks.
	/// </summary>
	public string? Email { get; private set; }

	public DateTimeOffset CreatedAt { get; private set; }
	public DateTimeOffset LastLoginAt { get; private set; }

	private ExternalLogin() { }

	public static ExternalLogin Link(Guid userId, ExternalIdentity identity, DateTimeOffset now)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(identity.Subject);

		return new ExternalLogin
		{
			Id = Guid.NewGuid(),
			UserId = userId,
			Provider = identity.Provider,
			Subject = identity.Subject,
			Email = identity.Email,
			CreatedAt = now,
			LastLoginAt = now,
		};
	}

	/// <summary>
	/// Records a sign-in through this link, refreshing the stored address if
	/// the provider now reports a different one.
	/// </summary>
	public void RecordLogin(ExternalIdentity identity, DateTimeOffset now)
	{
		LastLoginAt = now;

		if (!string.IsNullOrWhiteSpace(identity.Email))
		{
			Email = identity.Email;
		}
	}

	/// <summary>
	/// Rebuilds a link from stored columns. See <see cref="User.Rehydrate"/>
	/// for why this door exists.
	/// </summary>
	public static ExternalLogin Rehydrate(
		Guid id,
		Guid userId,
		AuthProvider provider,
		string subject,
		string? email,
		DateTimeOffset createdAt,
		DateTimeOffset lastLoginAt
	) =>
		new()
		{
			Id = id,
			UserId = userId,
			Provider = provider,
			Subject = subject,
			Email = email,
			CreatedAt = createdAt,
			LastLoginAt = lastLoginAt,
		};
}
