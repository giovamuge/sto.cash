namespace StoCash.Domain.Payouts;

/// <summary>
/// What an account's QR code holds — the one definition the phone's cards and
/// the Wallet pass both print. A bank account is the EPC transfer code with no
/// amount, so the payer's banking app fills in IBAN and holder and asks for
/// the sum; PayPal, Revolut and Satispay are their payment links. Null when
/// nothing can be scanned (an IBAN with no holder name).
/// </summary>
public static class PayoutCode
{
	public static string? For(
		string? iban,
		string? holderName,
		string? bic,
		string? payPalHandle,
		string? satispayHandle,
		string? revolutHandle
	)
	{
		if (!string.IsNullOrWhiteSpace(iban))
		{
			return string.IsNullOrWhiteSpace(holderName)
				? null
				: EpcPayload.Build(holderName, iban, bic: bic);
		}

		if (!string.IsNullOrWhiteSpace(payPalHandle))
		{
			return PayoutLinks.PayPal(payPalHandle);
		}

		if (!string.IsNullOrWhiteSpace(revolutHandle))
		{
			return PayoutLinks.Revolut(revolutHandle);
		}

		return string.IsNullOrWhiteSpace(satispayHandle)
			? null
			: PayoutLinks.Satispay(satispayHandle);
	}

	public static string? For(PayoutAccount account) =>
		For(
			account.Iban,
			account.HolderName,
			account.Bic,
			account.PayPalHandle,
			account.SatispayHandle,
			account.RevolutHandle
		);
}
