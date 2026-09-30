using System.Net.Http.Json;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Json;

namespace StoCash.Mobile.Client;

/// <summary>Editing, promoting and removing a payout account.</summary>
public sealed partial class StoCashApiClient
{
	/// <summary>Replaces the name and every method at once — the API's edit is total.</summary>
	public Task<PayoutAccountResponse> UpdatePayoutAccountAsync(
		Guid id,
		CreatePayoutAccountRequest request,
		CancellationToken cancellationToken = default
	) =>
		WriteAsync(
			HttpMethod.Put,
			$"/payout-accounts/{id}",
			request,
			StoCashJsonContext.Default.CreatePayoutAccountRequest,
			StoCashJsonContext.Default.PayoutAccountResponse,
			cancellationToken
		);

	public Task SetDefaultPayoutAccountAsync(
		Guid id,
		CancellationToken cancellationToken = default
	) => CommandAsync(HttpMethod.Post, $"/payout-accounts/{id}/default", null, cancellationToken);

	/// <summary>The API hands the default role to another account when this one held it.</summary>
	public Task DeletePayoutAccountAsync(Guid id, CancellationToken cancellationToken = default) =>
		CommandAsync(HttpMethod.Delete, $"/payout-accounts/{id}", null, cancellationToken);
}
