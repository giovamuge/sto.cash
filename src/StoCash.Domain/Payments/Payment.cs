using StoCash.Domain.Internal;
using StoCash.Domain.Webhooks;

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

	/// <summary>
	/// The account this payment belongs to. Required, and required to be
	/// checked: the tokenless fallback tiers search by amount or IBAN, and
	/// without narrowing that search to one owner a notification arriving for
	/// one customer can confirm an identically-shaped payment belonging to
	/// another.
	/// </summary>
	public Guid OwnerUserId { get; private set; }

	public string Token { get; private set; } = string.Empty;
	public decimal Amount { get; private set; }
	public string Currency { get; private set; } = string.Empty;
	public string? ExpectedPayerIban { get; private set; }

	/// <summary>
	/// Who this payment is owed by, as the owner wants to read it back — a
	/// label, not an identity, and one the payer never sees. It exists because
	/// a ledger of opaque tokens and amounts is unreadable to the person who
	/// created the rows, and the alternative they reach for otherwise is
	/// encoding a name into the token, which the token rules forbid.
	///
	/// Reconciliation may compare it to a counterparty named in a notification,
	/// but only to rank candidates that already agree on amount or IBAN. It can
	/// break a tie; it can never find, identify or settle a payment on its own,
	/// so nothing about a payment depends on the owner having filled it in or
	/// on their having spelled it the way the bank does.
	/// </summary>
	public string? PayerName { get; private set; }

	/// <summary>
	/// What the payment is for — "Cena di sabato", "Affitto marzo" — in the
	/// owner's words. Unlike <see cref="PayerName"/> it is written <i>for</i>
	/// the payer and shown on their page: a request that names only an amount
	/// and a code reads like a phishing message. Never used for matching.
	/// </summary>
	public string? Description { get; private set; }

	/// <summary>Short enough for a phone screen and a bank's reference field.</summary>
	public const int DescriptionMaxLength = 140;

	/// <summary>
	/// Optional URL called once this payment is reconciled, so an integrating
	/// service learns about it without polling. Set per payment rather than
	/// per account: the service creating the payment is the one that knows
	/// where it wants to be called back.
	///
	/// May contain <c>{placeholder}</c> markers — see
	/// <see cref="Webhooks.PaymentCallbackPlaceholders"/>. Anything else in
	/// the URL, including a token the receiver uses to authenticate the call,
	/// is passed through untouched.
	/// </summary>
	public string? CallbackUrl { get; private set; }

	/// <summary>When the callback last succeeded. Null if never delivered.</summary>
	public DateTimeOffset? CallbackNotifiedAt { get; private set; }

	/// <summary>
	/// Which payout account the payer should send money to. Null means the
	/// owner's default is used — so somebody with one account never has to
	/// choose, and somebody invoicing from two can.
	/// </summary>
	public Guid? PayoutAccountId { get; private set; }
	public PaymentStatus Status { get; private set; }
	public DateTimeOffset CreatedAt { get; private set; }
	public DateTimeOffset ExpiresAt { get; private set; }
	public DateTimeOffset? PaidAt { get; private set; }

	private Payment() { }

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
