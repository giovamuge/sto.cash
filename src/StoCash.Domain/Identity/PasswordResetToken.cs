namespace StoCash.Domain.Identity;

/// <summary>
/// A single-use, short-lived token that lets whoever can read an account's
/// mail choose its next password. It names the account and nothing else: the
/// new password arrives with the token, never before it.
/// </summary>
public sealed class PasswordResetToken
{
	public Guid Id { get; private set; }
	public Guid UserId { get; private set; }
	public string TokenHash { get; private set; } = string.Empty;
	public DateTimeOffset CreatedAt { get; private set; }
	public DateTimeOffset ExpiresAt { get; private set; }
	public DateTimeOffset? ConsumedAt { get; private set; }

	private PasswordResetToken() { }

	public static IssuedPasswordReset Issue(Guid userId, DateTimeOffset now, TimeSpan lifetime)
	{
		if (lifetime <= TimeSpan.Zero)
		{
			throw new ArgumentOutOfRangeException(
				nameof(lifetime),
				"A reset token must be valid for some time."
			);
		}

		var token = CredentialToken.Generate(CredentialToken.PasswordResetPrefix);

		var reset = new PasswordResetToken
		{
			Id = Guid.NewGuid(),
			UserId = userId,
			TokenHash = CredentialToken.Hash(token),
			CreatedAt = now,
			ExpiresAt = now + lifetime,
		};

		return new IssuedPasswordReset(reset, token);
	}

	public bool IsRedeemable(DateTimeOffset now) => ConsumedAt is null && now < ExpiresAt;

	/// <summary>
	/// Spends the token. False when it was already used or has expired, so a
	/// replayed link cannot set a second password.
	/// </summary>
	public bool TryConsume(DateTimeOffset now)
	{
		if (!IsRedeemable(now))
		{
			return false;
		}

		ConsumedAt = now;
		return true;
	}

	/// <summary>Rebuilds a token from stored columns. See <see cref="User.Rehydrate"/>.</summary>
	public static PasswordResetToken Rehydrate(
		Guid id,
		Guid userId,
		string tokenHash,
		DateTimeOffset createdAt,
		DateTimeOffset expiresAt,
		DateTimeOffset? consumedAt
	) =>
		new()
		{
			Id = id,
			UserId = userId,
			TokenHash = tokenHash,
			CreatedAt = createdAt,
			ExpiresAt = expiresAt,
			ConsumedAt = consumedAt,
		};
}
