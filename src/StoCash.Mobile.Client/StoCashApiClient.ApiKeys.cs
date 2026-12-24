using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Json;

namespace StoCash.Mobile.Client;

/// <summary>Credentials for scripts and other services. A new key's secret is returned once.</summary>
public sealed partial class StoCashApiClient
{
	public Task<IReadOnlyList<ApiKeyResponse>> ListApiKeysAsync(
		CancellationToken cancellationToken = default
	) =>
		GetAsync(
			"/api-keys",
			StoCashJsonContext.Default.IReadOnlyListApiKeyResponse,
			cancellationToken
		);

	public Task<IssuedApiKeyResponse> CreateApiKeyAsync(
		string name,
		bool test = false,
		CancellationToken cancellationToken = default
	) =>
		WriteAsync(
			HttpMethod.Post,
			"/api-keys",
			new CreateApiKeyRequest(name, null, null, test),
			StoCashJsonContext.Default.CreateApiKeyRequest,
			StoCashJsonContext.Default.IssuedApiKeyResponse,
			cancellationToken
		);

	public Task RevokeApiKeyAsync(Guid id, CancellationToken cancellationToken = default) =>
		CommandAsync(HttpMethod.Post, $"/api-keys/{id}/revoke", null, cancellationToken);
}
