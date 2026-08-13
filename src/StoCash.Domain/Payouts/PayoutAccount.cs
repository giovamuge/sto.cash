using StoCash.Domain.Internal;
using StoCash.Domain.Payments;

namespace StoCash.Domain.Payouts;

/// <summary>
/// Where a user's money should arrive, and how a payer can send it.
///
/// This is the opposite end of <see cref="Payment.ExpectedPayerIban"/>, which
/// records the account money is expected to come *from* so a tokenless
/// notification can still be matched. Confusing the two would show a payer the
/// wrong IBAN, so they live on different entities entirely.
///
/// An account holds whichever methods the user has: a SEPA account for the QR
/// code, a PayPal handle, a Satispay handle. At least one is required — an
/// account offering no way to pay is a form with no purpose.
/// </summary>
public sealed class PayoutAccount
{
	public Guid Id { get; private set; }
	public Guid OwnerUserId { get; private set; }

	/// <summary>How the owner tells their accounts apart.</summary>
	public string DisplayName { get; private set; } = string.Empty;

	public string? Iban { get; private set; }

	/// <summary>
	/// The account holder's name. Required whenever an IBAN is present:
	/// EPC069-12 makes the beneficiary name mandatory, so an IBAN without one
	/// cannot produce a QR code and would silently degrade the payer's page.
	/// </summary>
	public string? HolderName { get; private set; }

	/// <summary>
	/// Optional even for the QR: mandatory only in version 1 of the EPC
	/// standard, and StoCash emits version 2.
	/// </summary>
	public string? Bic { get; private set; }

	/// <summary>The handle alone — the paypal.me prefix is added when linking.</summary>
	public string? PayPalHandle { get; private set; }

	public string? SatispayHandle { get; private set; }

	/// <summary>Used by payments that name no account of their own.</summary>
	public bool IsDefault { get; private set; }

	public DateTimeOffset CreatedAt { get; private set; }

	/// <summary>Whether this account can produce a SEPA credit transfer QR.</summary>
	public bool SupportsSepaQr => !string.IsNullOrEmpty(Iban) && !string.IsNullOrEmpty(HolderName);

	private PayoutAccount() { }

	public static PayoutAccount Create(
		Guid ownerUserId,
		string displayName,
		DateTimeOffset now,
		string? iban = null,
		string? holderName = null,
		string? bic = null,
		string? payPalHandle = null,
		string? satispayHandle = null,
		bool isDefault = false
	)
	{
		if (ownerUserId == Guid.Empty)
		{
			throw new ArgumentException("An owner is required.", nameof(ownerUserId));
		}

		ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

		// Qualified: the property below shadows the Iban helper class.
		var normalizedIban = Payments.Iban.NormalizeOptional(iban, nameof(iban));
		var normalizedHolder = TextNormalization.TrimToNull(holderName);
		var paypal = NormalizeHandle(payPalHandle);
		var satispay = NormalizeHandle(satispayHandle);

		if (normalizedIban is not null && normalizedHolder is null)
		{
			throw new ArgumentException(
				"An account holder name is required alongside an IBAN.",
				nameof(holderName)
			);
		}

		if (normalizedIban is null && paypal is null && satispay is null)
		{
			throw new ArgumentException(
				"A payout account must carry at least one way to be paid.",
				nameof(iban)
			);
		}

		return new PayoutAccount
		{
			Id = Guid.NewGuid(),
			OwnerUserId = ownerUserId,
			DisplayName = displayName.Trim(),
			Iban = normalizedIban,
			HolderName = normalizedHolder,
			Bic = TextNormalization.TrimToNull(bic)?.ToUpperInvariant(),
			PayPalHandle = paypal,
			SatispayHandle = satispay,
			IsDefault = isDefault,
			CreatedAt = now,
		};
	}

	public void MarkDefault(bool isDefault) => IsDefault = isDefault;

	/// <summary>
	/// Accepts what people actually paste — a bare handle, an @handle, or the
	/// whole profile URL — and keeps only the handle.
	/// </summary>
	private static string? NormalizeHandle(string? value)
	{
		var trimmed = TextNormalization.TrimToNull(value);
		if (trimmed is null)
		{
			return null;
		}

		var handle = trimmed;
		var lastSlash = handle.LastIndexOf('/');
		if (lastSlash >= 0)
		{
			handle = handle[(lastSlash + 1)..];
		}

		return TextNormalization.TrimToNull(handle.TrimStart('@'));
	}
}
