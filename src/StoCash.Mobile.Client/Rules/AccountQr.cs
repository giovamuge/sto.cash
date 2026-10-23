using StoCash.Domain.Payouts;
using StoCash.Mobile.Client.Contracts;

namespace StoCash.Mobile.Client.Rules;

/// <summary>
/// What an account's QR holds — the domain's <see cref="PayoutCode"/>, the
/// same definition the API prints on the account's Wallet pass.
/// </summary>
public static class AccountQr
{
	public static string? PayloadFor(PayoutAccountResponse account) =>
		PayoutCode.For(
			account.Iban,
			account.HolderName,
			account.Bic,
			account.PayPalHandle,
			account.SatispayHandle,
			account.RevolutHandle
		);
}
