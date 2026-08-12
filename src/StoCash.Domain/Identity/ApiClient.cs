using StoCash.Domain.Internal;

namespace StoCash.Domain.Identity;

/// <summary>
/// An API key belonging to a user, for a script or third-party service acting
/// on its own behalf. The key is the credential itself — presented as a bearer
/// token on every request — rather than something exchanged for a short-lived
/// token, which is the model Stripe secret keys and GitHub personal access
/// tokens both use.
///
/// That model is only safe with the guardrails those two ship alongside it,
/// so they are part of this entity rather than left to the caller: a scannable
/// prefix, scopes limiting what the key can reach, an optional expiry, a
/// record of last use to make an unused key obvious, and revocation that takes
/// effect on the very next request.
/// </summary>
public sealed class ApiClient
{
	public Guid Id { get; private set; }
	public Guid OwnerUserId { get; private set; }
	public string Name { get; private set; } = string.Empty;

	/// <summary>
	/// The clear-text head of the key ("sk_X7K2"), kept so a user can tell
	/// their keys apart in a list. The rest is unrecoverable.
	/// </summary>
	public string KeyPreview { get; private set; } = string.Empty;

	public string SecretHash { get; private set; } = string.Empty;
	public IReadOnlyList<string> Scopes { get; private set; } = [];
	public DateTimeOffset CreatedAt { get; private set; }
	public DateTimeOffset? ExpiresAt { get; private set; }
	public DateTimeOffset? LastUsedAt { get; private set; }
	public DateTimeOffset? RevokedAt { get; private set; }

	private ApiClient() { }

	/// <summary>
	/// Mints a key and returns the secret alongside it. The secret is
	/// generated here rather than accepted as a parameter so a caller cannot
	/// supply a weak one or forget to hash it.
	/// </summary>
	public static IssuedApiKey Issue(
		Guid ownerUserId,
		string name,
		IReadOnlyList<string>? scopes,
		DateTimeOffset now,
		DateTimeOffset? expiresAt = null
	)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(name);

		if (expiresAt is not null && expiresAt <= now)
		{
			throw new ArgumentOutOfRangeException(
				nameof(expiresAt),
				"An API key cannot be issued already expired."
			);
		}

		var secret = CredentialToken.Generate(CredentialToken.ApiKeyPrefix);

		var client = new ApiClient
		{
			Id = Guid.NewGuid(),
			OwnerUserId = ownerUserId,
			Name = name.Trim(),
			KeyPreview = CredentialToken.Preview(secret),
			SecretHash = CredentialToken.Hash(secret),
			Scopes = TextNormalization.TrimAndDropBlanks(scopes),
			CreatedAt = now,
			ExpiresAt = expiresAt,
		};

		return new IssuedApiKey(client, secret);
	}

	public bool IsActive(DateTimeOffset now) =>
		RevokedAt is null && (ExpiresAt is null || now < ExpiresAt);

	/// <summary>
	/// Whether this key is allowed to reach a given capability. A key with no
	/// scopes at all is unrestricted, matching how both Stripe and GitHub
	/// treat their unrestricted keys — narrowing is opt-in.
	/// </summary>
	public bool HasScope(string scope) =>
		Scopes.Count == 0 || Scopes.Contains(scope, StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// Records that the key was just used. Returns whether the stored value
	/// actually moved, so the authentication path can skip a database write on
	/// every request of a busy client.
	/// </summary>
	public bool TouchLastUsed(DateTimeOffset now, TimeSpan resolution)
	{
		if (LastUsedAt is not null && now - LastUsedAt.Value < resolution)
		{
			return false;
		}

		LastUsedAt = now;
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
	/// Rebuilds a key from stored columns. See <see cref="User.Rehydrate"/>
	/// for why this door exists.
	/// </summary>
	public static ApiClient Rehydrate(
		Guid id,
		Guid ownerUserId,
		string name,
		string keyPreview,
		string secretHash,
		IReadOnlyList<string> scopes,
		DateTimeOffset createdAt,
		DateTimeOffset? expiresAt,
		DateTimeOffset? lastUsedAt,
		DateTimeOffset? revokedAt
	) =>
		new()
		{
			Id = id,
			OwnerUserId = ownerUserId,
			Name = name,
			KeyPreview = keyPreview,
			SecretHash = secretHash,
			Scopes = scopes,
			CreatedAt = createdAt,
			ExpiresAt = expiresAt,
			LastUsedAt = lastUsedAt,
			RevokedAt = revokedAt,
		};
}
