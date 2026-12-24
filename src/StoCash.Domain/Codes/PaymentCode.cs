using StoCash.Domain.Internal;
using StoCash.Domain.Payments;

namespace StoCash.Domain.Codes;

/// <summary>
/// One kind of order, priced by its owner: "Ceramics course fee, 25 EUR".
/// Its public link (<c>sto.cash/{slug}/{code}</c>) lets anyone ask to pay it,
/// and each payer who does gets an ordinary <see cref="Payment"/> with its own
/// token. The code is a price list entry, not a secret.
///
/// Amount, currency and payout account live here, on the server: a link can
/// only carry labels (who is paying, their own reference), so editing a URL
/// never changes what is owed or where it goes. Editing the code changes only
/// payments created afterwards.
/// </summary>
public sealed partial class PaymentCode
{
	public const int TitleMaxLength = Payment.DescriptionMaxLength;
	public const int MaxQuantityLimit = 99;

	public Guid Id { get; private set; }
	public Guid OwnerUserId { get; private set; }
	public string Code { get; private set; } = string.Empty;
	public string Title { get; private set; } = string.Empty;
	public decimal Amount { get; private set; }
	public string Currency { get; private set; } = string.Empty;

	/// <summary>Null means the owner's default account, as for any payment.</summary>
	public Guid? PayoutAccountId { get; private set; }

	public int MaxQuantity { get; private set; }
	public DateTimeOffset? ValidUntil { get; private set; }
	public int? MaxPayments { get; private set; }

	/// <summary>How many payments the link has created so far.</summary>
	public int IssuedCount { get; private set; }

	public bool IsActive { get; private set; }
	public DateTimeOffset CreatedAt { get; private set; }
	public DateTimeOffset UpdatedAt { get; private set; }

	private PaymentCode() { }

	public static PaymentCode Create(
		Guid ownerUserId,
		string code,
		PaymentCodeTerms terms,
		DateTimeOffset now,
		bool isActive = true
	)
	{
		if (ownerUserId == Guid.Empty)
		{
			throw new ArgumentException("An owner is required.", nameof(ownerUserId));
		}

		var paymentCode = new PaymentCode
		{
			Id = Guid.NewGuid(),
			OwnerUserId = ownerUserId,
			CreatedAt = now,
		};

		paymentCode.Update(code, terms, isActive, now);
		return paymentCode;
	}

	/// <summary>
	/// Replaces everything the owner edits at once, validated before anything
	/// is assigned so a rejected edit leaves the code as it was.
	/// </summary>
	public void Update(string code, PaymentCodeTerms terms, bool isActive, DateTimeOffset now)
	{
		ArgumentNullException.ThrowIfNull(terms);

		var normalizedCode =
			PaymentCodeValue.Normalize(code)
			?? throw new ArgumentException(
				$"The code must be {PaymentCodeValue.MinLength}–{PaymentCodeValue.MaxLength} letters or digits.",
				nameof(code)
			);

		var title = TextNormalization.TrimToNull(terms.Title);
		if (title is null || title.Length > TitleMaxLength)
		{
			throw new ArgumentException(
				$"A title of at most {TitleMaxLength} characters is required.",
				nameof(terms)
			);
		}

		if (terms.Amount <= 0)
		{
			throw new ArgumentException("The amount must be positive.", nameof(terms));
		}

		if (string.IsNullOrWhiteSpace(terms.Currency))
		{
			throw new ArgumentException("Currency is required.", nameof(terms));
		}

		if (terms.MaxQuantity is < 1 or > MaxQuantityLimit)
		{
			throw new ArgumentException(
				$"The maximum quantity must be between 1 and {MaxQuantityLimit}.",
				nameof(terms)
			);
		}

		if (terms.MaxPayments is < 1)
		{
			throw new ArgumentException("The payment limit must be at least 1.", nameof(terms));
		}

		Code = normalizedCode;
		Title = title;
		Amount = terms.Amount;
		Currency = terms.Currency.Trim().ToUpperInvariant();
		PayoutAccountId = terms.PayoutAccountId;
		MaxQuantity = terms.MaxQuantity;
		ValidUntil = terms.ValidUntil;
		MaxPayments = terms.MaxPayments;
		IsActive = isActive;
		UpdatedAt = now;
	}
}
