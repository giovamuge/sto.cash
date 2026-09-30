using System.Net.Http.Json;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Json;

namespace StoCash.Mobile.Client;

/// <summary>
/// Everything the console does beyond payments: creating the account, listing
/// and adding the places money arrives, and registering the senders whose mail
/// is worth reading.
///
/// Split from the payment calls because the two are read at different times —
/// one is the daily path, this is setup — and one file per concern keeps
/// either readable on its own.
/// </summary>
public sealed partial class StoCashApiClient
{
	public async Task<UserResponse> RegisterAsync(
		string email,
		string password,
		string? displayName,
		CancellationToken cancellationToken = default
	)
	{
		var response = await SendAsync(
				HttpMethod.Post,
				"/auth/register",
				JsonContent.Create(
					new RegisterRequest(email, password, displayName),
					StoCashJsonContext.Default.RegisterRequest
				),
				authenticated: false,
				cancellationToken
			)
			.ConfigureAwait(false);

		return await ReadAsync(response, StoCashJsonContext.Default.UserResponse, cancellationToken)
			.ConfigureAwait(false);
	}

	public async Task<UserResponse> MeAsync(CancellationToken cancellationToken = default)
	{
		var response = await SendAsync(HttpMethod.Get, "/auth/me", null, true, cancellationToken)
			.ConfigureAwait(false);
		return await ReadAsync(response, StoCashJsonContext.Default.UserResponse, cancellationToken)
			.ConfigureAwait(false);
	}

	public async Task SignOutAsync(CancellationToken cancellationToken = default)
	{
		var response = await SendAsync(
				HttpMethod.Post,
				"/auth/sign-out",
				null,
				true,
				cancellationToken
			)
			.ConfigureAwait(false);
		response.Dispose();
	}

	public async Task<IReadOnlyList<PayoutAccountResponse>> ListPayoutAccountsAsync(
		CancellationToken cancellationToken = default
	)
	{
		var response = await SendAsync(
				HttpMethod.Get,
				"/payout-accounts",
				null,
				true,
				cancellationToken
			)
			.ConfigureAwait(false);

		return await ReadAsync(
				response,
				StoCashJsonContext.Default.IReadOnlyListPayoutAccountResponse,
				cancellationToken
			)
			.ConfigureAwait(false);
	}

	public async Task<PayoutAccountResponse> CreatePayoutAccountAsync(
		CreatePayoutAccountRequest request,
		CancellationToken cancellationToken = default
	)
	{
		var response = await SendAsync(
				HttpMethod.Post,
				"/payout-accounts",
				JsonContent.Create(request, StoCashJsonContext.Default.CreatePayoutAccountRequest),
				authenticated: true,
				cancellationToken
			)
			.ConfigureAwait(false);

		return await ReadAsync(
				response,
				StoCashJsonContext.Default.PayoutAccountResponse,
				cancellationToken
			)
			.ConfigureAwait(false);
	}

	public async Task<IReadOnlyList<NotificationSourceResponse>> ListSourcesAsync(
		CancellationToken cancellationToken = default
	)
	{
		var response = await SendAsync(
				HttpMethod.Get,
				"/notification-sources",
				null,
				true,
				cancellationToken
			)
			.ConfigureAwait(false);

		return await ReadAsync(
				response,
				StoCashJsonContext.Default.IReadOnlyListNotificationSourceResponse,
				cancellationToken
			)
			.ConfigureAwait(false);
	}

	public async Task<NotificationSourceResponse> CreateSourceAsync(
		CreateNotificationSourceRequest request,
		CancellationToken cancellationToken = default
	)
	{
		var response = await SendAsync(
				HttpMethod.Post,
				"/notification-sources",
				JsonContent.Create(
					request,
					StoCashJsonContext.Default.CreateNotificationSourceRequest
				),
				authenticated: true,
				cancellationToken
			)
			.ConfigureAwait(false);

		return await ReadAsync(
				response,
				StoCashJsonContext.Default.NotificationSourceResponse,
				cancellationToken
			)
			.ConfigureAwait(false);
	}
}
