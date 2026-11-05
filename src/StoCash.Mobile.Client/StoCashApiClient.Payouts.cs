using System.Net.Http.Json;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Json;

namespace StoCash.Mobile.Client;

/// <summary>Editing, promoting and removing a payout account, and whether it is watched.</summary>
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

	/// <summary>
	/// Payments into this account are noticed automatically, from the bank's
	/// mail to that email. The bank's sender is shared with any other account
	/// at the same bank there.
	/// </summary>
	public Task<PayoutAccountResponse> EnableDetectionAsync(
		Guid id,
		EnableDetectionRequest request,
		CancellationToken cancellationToken = default
	) =>
		WriteAsync(
			HttpMethod.Put,
			$"/payout-accounts/{id}/detection",
			request,
			StoCashJsonContext.Default.EnableDetectionRequest,
			StoCashJsonContext.Default.PayoutAccountResponse,
			cancellationToken
		);

	/// <summary>Stops watching; the bank's sender goes once no account uses it.</summary>
	public Task DisableDetectionAsync(Guid id, CancellationToken cancellationToken = default) =>
		CommandAsync(
			HttpMethod.Delete,
			$"/payout-accounts/{id}/detection",
			null,
			cancellationToken
		);
}
