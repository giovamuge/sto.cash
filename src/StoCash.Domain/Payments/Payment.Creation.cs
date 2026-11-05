using StoCash.Domain.Internal;
using StoCash.Domain.Webhooks;

namespace StoCash.Domain.Payments;

// Validation and normalization at the door: nothing enters as a Payment
// without passing through here.
public sealed partial class Payment
{
	public static Payment Create(
		Guid ownerUserId,
		decimal amount,
		string currency,
		string token,
		DateTimeOffset now,
		TimeSpan expiration,
		string? expectedPayerIban = null,
		string? callbackUrl = null,
		Guid? payoutAccountId = null,
		string? payerName = null,
		string? description = null
	)
	{
		if (ownerUserId == Guid.Empty)
		{
			throw new ArgumentException("An owner is required.", nameof(ownerUserId));
		}

		if (amount <= 0)
		{
			throw new ArgumentOutOfRangeException(
				nameof(amount),
				"Payment amount must be positive."
			);
		}

		if (string.IsNullOrWhiteSpace(currency))
		{
			throw new ArgumentException("Currency is required.", nameof(currency));
		}

		if (string.IsNullOrWhiteSpace(token))
		{
			throw new ArgumentException("Token is required.", nameof(token));
		}

		var normalizedDescription = TextNormalization.TrimToNull(description);
		if (normalizedDescription?.Length > DescriptionMaxLength)
		{
			throw new ArgumentException(
				$"Description is longer than {DescriptionMaxLength} characters.",
				nameof(description)
			);
		}

		return new Payment
		{
			Id = Guid.NewGuid(),
			OwnerUserId = ownerUserId,
			Token = token,
			Amount = amount,
			Currency = currency.ToUpperInvariant(),
			ExpectedPayerIban = Iban.NormalizeOptional(
				expectedPayerIban,
				nameof(expectedPayerIban)
			),
			CallbackUrl = string.IsNullOrWhiteSpace(callbackUrl)
				? null
				: WebhookUrl.Normalize(callbackUrl, nameof(callbackUrl)),
			PayoutAccountId = payoutAccountId,
			PayerName = TextNormalization.TrimToNull(payerName),
			Description = normalizedDescription,
			Status = PaymentStatus.Pending,
			CreatedAt = now,
			ExpiresAt = now + expiration,
		};
	}
}
