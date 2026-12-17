using StoCash.Application.Validation;
using StoCash.Domain.Identity;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Application.Identity;

/// <summary>
/// Issues, lists and revokes the API keys a user holds.
///
/// Every operation is scoped to the owner rather than taking a key id alone:
/// a caller must not be able to revoke or inspect someone else's key by
/// guessing its id, and the safest place to enforce that is the only place
/// that loads it.
/// </summary>
public sealed class ApiKeyService(ApiClientStore apiClients, TimeProvider timeProvider)
{
	/// <summary>The same, with input a domain guard refuses returned as a result instead of thrown.</summary>
	public Task<Validated<IssuedApiKey>> TryIssueAsync(
		Guid ownerUserId,
		string name,
		IReadOnlyList<string>? scopes,
		DateTimeOffset? expiresAt = null,
		bool isTest = false,
		CancellationToken cancellationToken = default
	) =>
		Validated.RunAsync(() =>
			IssueAsync(ownerUserId, name, scopes, expiresAt, isTest, cancellationToken)
		);

	public async Task<IssuedApiKey> IssueAsync(
		Guid ownerUserId,
		string name,
		IReadOnlyList<string>? scopes,
		DateTimeOffset? expiresAt = null,
		bool isTest = false,
		CancellationToken cancellationToken = default
	)
	{
		var issued = ApiClient.Issue(
			ownerUserId,
			name,
			scopes,
			timeProvider.GetUtcNow(),
			expiresAt,
			isTest
		);

		await apiClients.AddAsync(issued.Client, cancellationToken);
		return issued;
	}

	public Task<IReadOnlyList<ApiClient>> ListAsync(
		Guid ownerUserId,
		CancellationToken cancellationToken = default
	) => apiClients.ListByOwnerAsync(ownerUserId, cancellationToken);

	/// <summary>
	/// Revokes a key the caller owns. Returns false when it does not exist,
	/// belongs to someone else, or was already revoked — the three are not
	/// distinguished, so probing ids reveals nothing.
	/// </summary>
	public async Task<bool> RevokeAsync(
		Guid ownerUserId,
		Guid keyId,
		CancellationToken cancellationToken = default
	)
	{
		var owned = await apiClients.ListByOwnerAsync(ownerUserId, cancellationToken);

		var client = owned.FirstOrDefault(candidate => candidate.Id == keyId);
		if (client is null || !client.Revoke(timeProvider.GetUtcNow()))
		{
			return false;
		}

		await apiClients.UpdateAsync(client, cancellationToken);
		return true;
	}
}
