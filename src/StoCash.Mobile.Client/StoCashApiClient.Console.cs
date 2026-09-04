using System.Net.Http.Json;
using StoCash.Domain.Payments;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Json;

namespace StoCash.Mobile.Client;

/// <summary>
/// The rest of the console: reviewing a payment, reading what the payer did
/// with its link, keeping accounts and sources in order, and the account-level
/// settings.
///
/// Third file of the same client rather than a second client — one place still
/// talks to the API, and splitting by concern only decides which file a call
/// is read in.
/// </summary>
public sealed partial class StoCashApiClient
{
	/// <summary>
	/// The whole ledger, or one state of it. Null is "all" rather than a
	/// separate call, because the two differ by a query string and nothing
	/// else.
	/// </summary>
	public async Task<IReadOnlyList<PaymentResponse>> ListPaymentsAsync(
		PaymentStatus? status = null,
		CancellationToken cancellationToken = default
	)
	{
		var path = status is { } filter ? $"/payments?status={filter}" : "/payments";
		var response = await SendAsync(HttpMethod.Get, path, null, true, cancellationToken)
			.ConfigureAwait(false);

		return await ReadAsync(
				response,
				StoCashJsonContext.Default.IReadOnlyListPaymentResponse,
				cancellationToken
			)
			.ConfigureAwait(false);
	}

	public async Task<PaymentResponse> GetPaymentAsync(
		Guid id,
		CancellationToken cancellationToken = default
	)
	{
		var response = await SendAsync(
				HttpMethod.Get,
				$"/payments/{id}",
				null,
				true,
				cancellationToken
			)
			.ConfigureAwait(false);
		return await ReadAsync(
				response,
				StoCashJsonContext.Default.PaymentResponse,
				cancellationToken
			)
			.ConfigureAwait(false);
	}

	public async Task<IReadOnlyList<PaymentLinkEventResponse>> GetActivityAsync(
		Guid id,
		CancellationToken cancellationToken = default
	)
	{
		var response = await SendAsync(
				HttpMethod.Get,
				$"/payments/{id}/activity",
				null,
				true,
				cancellationToken
			)
			.ConfigureAwait(false);

		return await ReadAsync(
				response,
				StoCashJsonContext.Default.IReadOnlyListPaymentLinkEventResponse,
				cancellationToken
			)
			.ConfigureAwait(false);
	}

	/// <summary>Manual confirmation of a payment the fallback left ambiguous.</summary>
	public async Task<PaymentResponse> ConfirmPaidAsync(
		Guid id,
		CancellationToken cancellationToken = default
	)
	{
		var response = await SendAsync(
				HttpMethod.Post,
				$"/payments/{id}/confirm-paid",
				null,
				true,
				cancellationToken
			)
			.ConfigureAwait(false);

		return await ReadAsync(
				response,
				StoCashJsonContext.Default.PaymentResponse,
				cancellationToken
			)
			.ConfigureAwait(false);
	}

	/// <summary>Sends a NeedsReview payment back to Pending.</summary>
	public async Task<PaymentResponse> DismissReviewAsync(
		Guid id,
		CancellationToken cancellationToken = default
	)
	{
		var response = await SendAsync(
				HttpMethod.Post,
				$"/payments/{id}/dismiss-review",
				null,
				true,
				cancellationToken
			)
			.ConfigureAwait(false);

		return await ReadAsync(
				response,
				StoCashJsonContext.Default.PaymentResponse,
				cancellationToken
			)
			.ConfigureAwait(false);
	}

	public async Task SetDefaultPayoutAccountAsync(
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		(
			await SendAsync(
					HttpMethod.Post,
					$"/payout-accounts/{id}/default",
					null,
					true,
					cancellationToken
				)
				.ConfigureAwait(false)
		).Dispose();

	public async Task DeletePayoutAccountAsync(
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		(
			await SendAsync(
					HttpMethod.Delete,
					$"/payout-accounts/{id}",
					null,
					true,
					cancellationToken
				)
				.ConfigureAwait(false)
		).Dispose();

	public async Task ResendSourceVerificationAsync(
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		(
			await SendAsync(
					HttpMethod.Post,
					$"/notification-sources/{id}/resend-verification",
					null,
					true,
					cancellationToken
				)
				.ConfigureAwait(false)
		).Dispose();

	public async Task<UserResponse> UpdateProfileAsync(
		string? displayName,
		string? defaultCallbackUrl,
		CancellationToken cancellationToken = default
	)
	{
		var response = await SendAsync(
				HttpMethod.Put,
				"/auth/me",
				JsonContent.Create(
					new UpdateProfileRequest(displayName, defaultCallbackUrl),
					StoCashJsonContext.Default.UpdateProfileRequest
				),
				authenticated: true,
				cancellationToken
			)
			.ConfigureAwait(false);

		return await ReadAsync(response, StoCashJsonContext.Default.UserResponse, cancellationToken)
			.ConfigureAwait(false);
	}

	public async Task SignOutEverywhereAsync(CancellationToken cancellationToken = default) =>
		(
			await SendAsync(
					HttpMethod.Post,
					"/auth/sign-out-everywhere",
					null,
					true,
					cancellationToken
				)
				.ConfigureAwait(false)
		).Dispose();

	public async Task<IngestionStatusResponse> GetIngestionStatusAsync(
		CancellationToken cancellationToken = default
	)
	{
		var response = await SendAsync(
				HttpMethod.Get,
				"/ingestion/status",
				null,
				true,
				cancellationToken
			)
			.ConfigureAwait(false);

		return await ReadAsync(
				response,
				StoCashJsonContext.Default.IngestionStatusResponse,
				cancellationToken
			)
			.ConfigureAwait(false);
	}
}
