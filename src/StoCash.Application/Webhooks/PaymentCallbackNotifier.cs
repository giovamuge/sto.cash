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
///
/// Deliveries are signed with the owning account's webhook key. They used to
/// be signed with the payment's own token, on the grounds that the receiver
/// already held it — so does the payer, by design, which made the signature
/// forgeable by the one person with a motive. See
/// <see cref="Domain.Identity.User.WebhookSecret"/>.
/// </summary>
public sealed class PaymentCallbackNotifier(
	HttpClient httpClient,
	CallbackUrlPolicy policy,
	WebhookSecretService webhookSecrets,
	TimeProvider timeProvider,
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

		// Looked up only once there is somewhere to send the delivery: a payment
		// with no callback URL should cost no query at all.
		var signingSecret = await webhookSecrets.FindSecretAsync(
			payment.OwnerUserId,
			cancellationToken
		);

		try
		{
			using var request = new HttpRequestMessage(HttpMethod.Get, url);

			if (signingSecret is { Length: > 0 } secret)
			{
				request.Headers.TryAddWithoutValidation(
					WebhookSignature.HeaderName,
					WebhookSignature.Create(secret, url, timeProvider.GetUtcNow())
				);
			}
			else
			{
				// Unsigned rather than not at all: refusing would silently stop
				// callbacks for every account that upgraded into this.
				logger.LogWarning(
					"Callback for payment {PaymentId} is unsigned: the account has issued no "
						+ "webhook signing key",
					payment.Id
				);
			}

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
