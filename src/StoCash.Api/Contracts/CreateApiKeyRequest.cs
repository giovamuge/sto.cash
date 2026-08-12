namespace StoCash.Api.Contracts;

/// <param name="Name">How the owner recognizes this key in a list.</param>
/// <param name="Scopes">
/// What the key may reach. Omit or leave empty for an unrestricted key.
/// </param>
/// <param name="ExpiresAt">Optional expiry. Omit for a key that never expires.</param>
public sealed record CreateApiKeyRequest(
	string Name,
	IReadOnlyList<string>? Scopes,
	DateTimeOffset? ExpiresAt
);
