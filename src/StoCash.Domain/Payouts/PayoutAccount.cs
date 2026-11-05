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
/// code, a PayPal, Satispay or Revolut handle. At least one is required — an
/// account offering no way to pay is a form with no purpose. The rules that
/// turn what a user pasted into those values live in
/// <c>PayoutAccount.Details.cs</c>, shared by creation and editing.
/// </summary>
public sealed partial class PayoutAccount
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

	/// <summary>The Revtag alone — the revolut.me prefix is added when linking.</summary>
	public string? RevolutHandle { get; private set; }

	/// <summary>
	/// The bank sender, on one of the owner's mailboxes, whose notifications
	/// report on this account. Null when nothing watches it. Several accounts
	/// at one bank point at the same source: its mail rarely says which of
	/// them the money reached. Descriptive only — reconciliation matches by
	/// sender and payment, never by this.
	/// </summary>
	public Guid? NotificationSourceId { get; private set; }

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
		PayoutDetails details,
		bool isDefault = false
	)
	{
		if (ownerUserId == Guid.Empty)
		{
			throw new ArgumentException("An owner is required.", nameof(ownerUserId));
		}

		var account = new PayoutAccount
		{
			Id = Guid.NewGuid(),
			OwnerUserId = ownerUserId,
			IsDefault = isDefault,
			CreatedAt = now,
		};

		account.Update(displayName, details);
		return account;
	}

	/// <summary>
	/// Replaces the name and every method at once. Validated as a whole before
	/// anything is assigned, so a rejected edit leaves the account exactly as
	/// it was rather than half-changed.
	/// </summary>
	public void Update(string displayName, PayoutDetails details)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
		ArgumentNullException.ThrowIfNull(details);

		var normalized = Normalize(details);

		DisplayName = displayName.Trim();
		Iban = normalized.Iban;
		HolderName = normalized.HolderName;
		Bic = normalized.Bic;
		PayPalHandle = normalized.PayPalHandle;
		SatispayHandle = normalized.SatispayHandle;
		RevolutHandle = normalized.RevolutHandle;
	}

	public void MarkDefault(bool isDefault) => IsDefault = isDefault;

	/// <summary>Points the account at the source that watches it, or at none.</summary>
	public void WatchWith(Guid? notificationSourceId) =>
		NotificationSourceId = notificationSourceId == Guid.Empty ? null : notificationSourceId;
}
