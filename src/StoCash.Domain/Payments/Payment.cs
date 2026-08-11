namespace StoCash.Domain.Payments;

/// <summary>
/// A payment StoCash is waiting to see confirmed by a provider notification.
///
/// State transitions live on the entity itself and are expressed as
/// <see cref="PaymentMatchResult"/> / <see cref="PaymentReviewResult"/>
/// returns rather than exceptions, so reconciliation — where a mismatch is a
/// normal outcome, not a fault — never drives control flow through throws.
/// </summary>
public sealed partial class Payment
{
	public Guid Id { get; private set; }
	public string Token { get; private set; } = string.Empty;
	public decimal Amount { get; private set; }
	public string Currency { get; private set; } = string.Empty;
	public string? ExpectedPayerIban { get; private set; }
	public PaymentStatus Status { get; private set; }
	public DateTimeOffset CreatedAt { get; private set; }
	public DateTimeOffset ExpiresAt { get; private set; }
	public DateTimeOffset? PaidAt { get; private set; }

	private Payment() { }

	public static Payment Create(
		decimal amount,
		string currency,
		string token,
		DateTimeOffset now,
		TimeSpan expiration,
		string? expectedPayerIban = null
	)
	{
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

		return new Payment
		{
			Id = Guid.NewGuid(),
			Token = token,
			Amount = amount,
			Currency = currency.ToUpperInvariant(),
			ExpectedPayerIban = Iban.NormalizeOptional(
				expectedPayerIban,
				nameof(expectedPayerIban)
			),
			Status = PaymentStatus.Pending,
			CreatedAt = now,
			ExpiresAt = now + expiration,
		};
	}
}
