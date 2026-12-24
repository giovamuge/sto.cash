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
	public Task<IReadOnlyList<PaymentResponse>> ListPaymentsAsync(
		PaymentStatus? status = null,
		CancellationToken cancellationToken = default
	) =>
		GetAsync(
			status is { } filter ? $"/payments?status={filter}" : "/payments",
			StoCashJsonContext.Default.IReadOnlyListPaymentResponse,
			cancellationToken
		);

	/// <summary>One page of the ledger, newest first, by the API's cursor.</summary>
	public Task<Page<PaymentResponse>> ListPaymentsPageAsync(
		PaymentStatus? status,
		ListPage page,
		CancellationToken cancellationToken = default
	)
	{
		var path = $"/payments?limit={page.Limit}";
		if (status is { } filter)
		{
			path += $"&status={filter}";
		}
		if (page.Cursor is not null)
		{
			path += $"&cursor={Uri.EscapeDataString(page.Cursor)}";
		}
		return GetPageAsync(
			path,
			StoCashJsonContext.Default.IReadOnlyListPaymentResponse,
			cancellationToken
		);
	}

	/// <summary>The counts beside the console's navigation, counted by the API.</summary>
	public Task<OwnerSummaryResponse> GetSummaryAsync(
		CancellationToken cancellationToken = default
	) =>
		GetAsync("/me/summary", StoCashJsonContext.Default.OwnerSummaryResponse, cancellationToken);

	/// <summary>The Cloud plan and its usage; <c>Plan</c> is null on a self-hosted server.</summary>
	public Task<PlanResponse> GetPlanAsync(CancellationToken cancellationToken = default) =>
		GetAsync("/me/plan", StoCashJsonContext.Default.PlanResponse, cancellationToken);

	public Task<PaymentResponse> GetPaymentAsync(
		Guid id,
		CancellationToken cancellationToken = default
	) => GetAsync($"/payments/{id}", StoCashJsonContext.Default.PaymentResponse, cancellationToken);

	public Task<IReadOnlyList<PaymentLinkEventResponse>> GetActivityAsync(
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		GetAsync(
			$"/payments/{id}/activity",
			StoCashJsonContext.Default.IReadOnlyListPaymentLinkEventResponse,
			cancellationToken
		);

	/// <summary>Manual confirmation of a payment the fallback left ambiguous.</summary>
	public Task<PaymentResponse> ConfirmPaidAsync(
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		PostAsync(
			$"/payments/{id}/confirm-paid",
			StoCashJsonContext.Default.PaymentResponse,
			cancellationToken
		);

	/// <summary>Sends a NeedsReview payment back to Pending.</summary>
	public Task<PaymentResponse> DismissReviewAsync(
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		PostAsync(
			$"/payments/{id}/dismiss-review",
			StoCashJsonContext.Default.PaymentResponse,
			cancellationToken
		);

	public Task<UserResponse> UpdateProfileAsync(
		string? displayName,
		string? defaultCallbackUrl,
		CancellationToken cancellationToken = default
	) =>
		WriteAsync(
			HttpMethod.Put,
			"/auth/me",
			new UpdateProfileRequest(displayName, defaultCallbackUrl),
			StoCashJsonContext.Default.UpdateProfileRequest,
			StoCashJsonContext.Default.UserResponse,
			cancellationToken
		);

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

	public Task<IngestionStatusResponse> GetIngestionStatusAsync(
		CancellationToken cancellationToken = default
	) =>
		GetAsync(
			"/ingestion/status",
			StoCashJsonContext.Default.IngestionStatusResponse,
			cancellationToken
		);
}
