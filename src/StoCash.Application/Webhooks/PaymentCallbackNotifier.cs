using Microsoft.Extensions.Logging;
using StoCash.Domain.Payments;
using StoCash.Domain.Webhooks;

namespace StoCash.Application.Webhooks;

/// <summary>
/// Calls a payment's registered callback URL once it has been reconciled.
///
/// Delivery is best-effort and never propagates: the payment is already paid
/// and persisted by the time this runs, so an integrator's server being down
/// must not fail the reconciliation that produced the event. Failures are
/// logged and left visible on the payment.
/// </summary>
public sealed class PaymentCallbackNotifier(
	HttpClient httpClient,
	CallbackUrlPolicy policy,
	ILogger<PaymentCallbackNotifier> logger
)
{
	public async Task<bool> NotifyAsync(
		Payment payment,
		CancellationToken cancellationToken = default
	)
	{
		if (payment.CallbackUrl is not { Length: > 0 } template)
		{
			return false;
		}

		var url = WebhookUrl.Expand(template, PaymentCallbackPlaceholders.For(payment));

		if (!await policy.IsAllowedAsync(url, cancellationToken))
		{
			logger.LogWarning(
				"Refused callback for payment {PaymentId}: destination is not permitted",
				payment.Id
			);
			return false;
		}

		try
		{
			using var request = new HttpRequestMessage(HttpMethod.Get, url);

			// Signed with the payment's own token, which the receiver already
			// holds — it created the payment. That gives integrity and replay
			// protection with nothing extra to configure, for receivers that
			// want more than a secret embedded in the URL.
			request.Headers.TryAddWithoutValidation(
				WebhookSignature.HeaderName,
				WebhookSignature.Create(payment.Token, url, DateTimeOffset.UtcNow)
			);

			using var response = await httpClient.SendAsync(request, cancellationToken);

			if (!response.IsSuccessStatusCode)
			{
				logger.LogWarning(
					"Callback for payment {PaymentId} returned {StatusCode}",
					payment.Id,
					(int)response.StatusCode
				);
				return false;
			}

			return true;
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogWarning(ex, "Callback for payment {PaymentId} failed", payment.Id);
			return false;
		}
	}
}
