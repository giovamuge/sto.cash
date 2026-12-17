using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Json;

namespace StoCash.Mobile.Client;

/// <summary>Payment codes: a fixed price per kind of order, each with its own link.</summary>
public sealed partial class StoCashApiClient
{
	public Task<IReadOnlyList<PaymentCodeResponse>> ListPaymentCodesAsync(
		CancellationToken cancellationToken = default
	) =>
		GetAsync(
			"/payment-codes",
			StoCashJsonContext.Default.IReadOnlyListPaymentCodeResponse,
			cancellationToken
		);

	/// <summary>A taken code name is refused as a bad request.</summary>
	public Task<PaymentCodeResponse> CreatePaymentCodeAsync(
		SavePaymentCodeRequest request,
		CancellationToken cancellationToken = default
	) =>
		WriteAsync(
			HttpMethod.Post,
			"/payment-codes",
			request,
			StoCashJsonContext.Default.SavePaymentCodeRequest,
			StoCashJsonContext.Default.PaymentCodeResponse,
			cancellationToken
		);

	/// <summary>The edit is total, like the console's; it changes only payments created after it.</summary>
	public Task<PaymentCodeResponse> UpdatePaymentCodeAsync(
		Guid id,
		SavePaymentCodeRequest request,
		CancellationToken cancellationToken = default
	) =>
		WriteAsync(
			HttpMethod.Put,
			$"/payment-codes/{id}",
			request,
			StoCashJsonContext.Default.SavePaymentCodeRequest,
			StoCashJsonContext.Default.PaymentCodeResponse,
			cancellationToken
		);
}
