using StoCash.Domain.Identity;

namespace StoCash.Api.Contracts;

/// <summary>
/// An API key as the API reports it. <see cref="KeyPreview"/> is the only part
/// of the secret that survives storage — enough to tell two keys apart, and
/// useless to anyone who intercepts it.
/// </summary>
public sealed record ApiKeyResponse(
	Guid Id,
	string Name,
	string KeyPreview,
	IReadOnlyList<string> Scopes,
	DateTimeOffset CreatedAt,
	DateTimeOffset? ExpiresAt,
	DateTimeOffset? LastUsedAt,
	DateTimeOffset? RevokedAt,
	bool Test
)
{
	public static ApiKeyResponse FromDomain(ApiClient client) =>
		new(
			client.Id,
			client.Name,
			client.KeyPreview,
			client.Scopes,
			client.CreatedAt,
			client.ExpiresAt,
			client.LastUsedAt,
			client.RevokedAt,
			client.IsTest
		);
}
