using StoCash.Domain.Payouts;

namespace StoCash.Api.Contracts;

/// <summary>
/// Creates or replaces a payout account. The same shape serves both, because
/// an edit replaces every method at once — see <see cref="PayoutAccount.Update"/>.
/// </summary>
/// <param name="DisplayName">How the owner tells their accounts apart.</param>
/// <param name="Iban">Account money should arrive in. Requires HolderName.</param>
/// <param name="HolderName">
/// Beneficiary name. Mandatory in EPC069-12, so an IBAN without one cannot
/// produce a QR code.
/// </param>
/// <param name="Bic">Optional — only version 1 of the QR standard required it.</param>
/// <param name="PayPalHandle">Handle, @handle or full paypal.me URL.</param>
/// <param name="SatispayHandle">Handle, @handle or full profile URL.</param>
/// <param name="RevolutHandle">Revtag, @revtag or full revolut.me URL.</param>
public sealed record CreatePayoutAccountRequest(
	string DisplayName,
	string? Iban = null,
	string? HolderName = null,
	string? Bic = null,
	string? PayPalHandle = null,
	string? SatispayHandle = null,
	string? RevolutHandle = null
)
{
	public PayoutDetails ToDetails() =>
		new(Iban, HolderName, Bic, PayPalHandle, SatispayHandle, RevolutHandle);
}
