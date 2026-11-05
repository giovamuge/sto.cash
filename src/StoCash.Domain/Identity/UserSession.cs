namespace StoCash.Domain.Identity;

/// <summary>
/// A signed-in user's bearer credential. Only the SHA-256 digest of the token
/// is kept, so a copy of the database does not hand over anyone's live
/// session, and StoCash itself cannot reproduce a token it has issued.
///
/// Nothing about the client is recorded — no IP address, no user agent. A
/// session needs to answer "is this token still valid, and for whom", and
/// storing more would be building a browsing history nobody asked for.
///
/// Expiry is sliding within an absolute ceiling: ordinary use keeps a session
/// alive, but it cannot be renewed forever without signing in again.
/// </summary>
public sealed class UserSession
{
	public Guid Id { get; private set; }
	public Guid UserId { get; private set; }
	public string TokenHash { get; private set; } = string.Empty;
	public DateTimeOffset CreatedAt { get; private set; }
	public DateTimeOffset ExpiresAt { get; private set; }

	/// <summary>The point past which sliding renewal stops working.</summary>
	public DateTimeOffset AbsoluteExpiresAt { get; private set; }

	public DateTimeOffset LastSeenAt { get; private set; }
	public DateTimeOffset? RevokedAt { get; private set; }

	private UserSession() { }

	/// <summary>
	/// Mints a session and returns the clear-text token alongside it. The
	/// token exists in memory for exactly this one call chain: it goes to the
	/// caller and is never persisted, so there is no second chance to read it.
	/// </summary>
	public static IssuedSession Issue(
		Guid userId,
		DateTimeOffset now,
		TimeSpan idleLifetime,
		TimeSpan absoluteLifetime
	)
	{
		var token = CredentialToken.Generate(CredentialToken.SessionPrefix);
		var absolute = now + absoluteLifetime;

		var session = new UserSession
		{
			Id = Guid.NewGuid(),
			UserId = userId,
			TokenHash = CredentialToken.Hash(token),
			CreatedAt = now,
			ExpiresAt = Earliest(now + idleLifetime, absolute),
			AbsoluteExpiresAt = absolute,
			LastSeenAt = now,
		};

		return new IssuedSession(session, token);
	}

	public bool IsActive(DateTimeOffset now) => RevokedAt is null && now < ExpiresAt;

	/// <summary>
	/// Extends an active session on use, never past its absolute ceiling.
	/// Returns whether the change is worth saving: only when the deadline
	/// moves by at least <paramref name="resolution"/>. Any later request
	/// moves it a little, so without the floor every authenticated request
	/// would also be a write — on SQLite's one writer, which the worker needs.
	/// </summary>
	public bool Slide(DateTimeOffset now, TimeSpan idleLifetime, TimeSpan resolution)
	{
		if (!IsActive(now))
		{
			return false;
		}

		var extended = Earliest(now + idleLifetime, AbsoluteExpiresAt);
		if (extended - ExpiresAt < resolution)
		{
			LastSeenAt = now;
			return false;
		}

		ExpiresAt = extended;
		LastSeenAt = now;
		return true;
	}

	public bool Revoke(DateTimeOffset now)
	{
		if (RevokedAt is not null)
		{
			return false;
		}

		RevokedAt = now;
		return true;
	}

	/// <summary>
	/// Rebuilds a session from stored columns. See <see cref="User.Rehydrate"/>
	/// for why this door exists.
	/// </summary>
	public static UserSession Rehydrate(
		Guid id,
		Guid userId,
		string tokenHash,
		DateTimeOffset createdAt,
		DateTimeOffset expiresAt,
		DateTimeOffset absoluteExpiresAt,
		DateTimeOffset lastSeenAt,
		DateTimeOffset? revokedAt
	) =>
		new()
		{
			Id = id,
			UserId = userId,
			TokenHash = tokenHash,
			CreatedAt = createdAt,
			ExpiresAt = expiresAt,
			AbsoluteExpiresAt = absoluteExpiresAt,
			LastSeenAt = lastSeenAt,
			RevokedAt = revokedAt,
		};

	private static DateTimeOffset Earliest(DateTimeOffset left, DateTimeOffset right) =>
		left < right ? left : right;
}
