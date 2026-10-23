using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Json;

namespace StoCash.Mobile.Client;

/// <summary>Payout accounts as Apple Wallet passes.</summary>
public sealed partial class StoCashApiClient
{
	public Task<WalletStatusResponse> GetWalletStatusAsync(
		CancellationToken cancellationToken = default
	) =>
		GetAsync(
			"/wallet/status",
			StoCashJsonContext.Default.WalletStatusResponse,
			cancellationToken
		);

	/// <summary>The signed .pkpass for one account, as Wallet wants the bytes.</summary>
	public async Task<byte[]> GetWalletPassAsync(
		Guid accountId,
		CancellationToken cancellationToken = default
	)
	{
		using var response = await SendAsync(
				HttpMethod.Get,
				$"/payout-accounts/{accountId}/wallet-pass",
				null,
				authenticated: true,
				cancellationToken
			)
			.ConfigureAwait(false);
		await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
		return await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
	}
}
