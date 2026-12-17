namespace StoCash.Domain.Identity;

public sealed partial class ApiClient
{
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
		DateTimeOffset? revokedAt,
		bool isTest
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
			IsTest = isTest,
		};
}
