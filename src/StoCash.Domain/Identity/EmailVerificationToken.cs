namespace StoCash.Domain.Identity;

/// <summary>
/// A single-use, short-lived token proving that whoever holds it can read the
/// mail sent to a given address.
///
/// The address being verified is stored on the token rather than read from the
/// user at redemption time. That matters: if someone requests verification and
/// then changes their address, the outstanding link must not confirm the new
/// one — otherwise the check proves nothing about the address it ends up
/// marking as verified.
/// </summary>
public sealed class EmailVerificationToken
{
	public Guid Id { get; private set; }
	public Guid UserId { get; private set; }
	public string TokenHash { get; private set; } = string.Empty;

	/// <summary>The address this token proves, captured at issue time.</summary>
	public string Email { get; private set; } = string.Empty;

	public DateTimeOffset CreatedAt { get; private set; }
	public DateTimeOffset ExpiresAt { get; private set; }
	public DateTimeOffset? ConsumedAt { get; private set; }

	private EmailVerificationToken() { }

	public static IssuedEmailVerification Issue(
		Guid userId,
		string email,
		DateTimeOffset now,
		TimeSpan lifetime
	)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(email);

		if (lifetime <= TimeSpan.Zero)
		{
			throw new ArgumentOutOfRangeException(
				nameof(lifetime),
				"A verification token must be valid for some time."
			);
		}

		var token = CredentialToken.Generate(CredentialToken.EmailVerificationPrefix);

		var verification = new EmailVerificationToken
		{
			Id = Guid.NewGuid(),
			UserId = userId,
			TokenHash = CredentialToken.Hash(token),
			Email = email,
			CreatedAt = now,
			ExpiresAt = now + lifetime,
		};

		return new IssuedEmailVerification(verification, token);
	}

	public bool IsRedeemable(DateTimeOffset now) => ConsumedAt is null && now < ExpiresAt;

	/// <summary>
	/// Spends the token. Returns false when it was already used or has
	/// expired, so a replayed link is a plain "no" rather than a second
	/// confirmation.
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

	/// <summary>
	/// Rebuilds a token from stored columns. See <see cref="User.Rehydrate"/>
	/// for why this door exists.
	/// </summary>
	public static EmailVerificationToken Rehydrate(
		Guid id,
		Guid userId,
		string tokenHash,
		string email,
		DateTimeOffset createdAt,
		DateTimeOffset expiresAt,
		DateTimeOffset? consumedAt
	) =>
		new()
		{
			Id = id,
			UserId = userId,
			TokenHash = tokenHash,
			Email = email,
			CreatedAt = createdAt,
			ExpiresAt = expiresAt,
			ConsumedAt = consumedAt,
		};
}
