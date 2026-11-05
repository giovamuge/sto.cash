using StoCash.Mobile.Client.Contracts;

namespace StoCash.Mobile.Client.Rules;

/// <summary>The four ways a payee can be paid, in the order the console shows them.</summary>
public enum PayoutKind
{
	Bank,
	PayPal,
	Revolut,
	Satispay,
}

public static class PayoutKinds
{
	public static IReadOnlyList<PayoutKind> All { get; } =
	[PayoutKind.Bank, PayoutKind.PayPal, PayoutKind.Revolut, PayoutKind.Satispay];

	/// <summary>
	/// The kind an account presents itself as — the console's displayKindOf
	/// (web/lib/payouts/method.ts), tested with the same cases. A record
	/// carrying several is shown as the transfer it mostly is, since that is the
	/// method with the QR code and the detection; one carrying none (the API
	/// does not issue one) is a transfer too, never one of the services.
	/// </summary>
	public static PayoutKind Of(PayoutAccountResponse account) =>
		!string.IsNullOrEmpty(account.Iban) ? PayoutKind.Bank
		: !string.IsNullOrEmpty(account.PayPalHandle) ? PayoutKind.PayPal
		: !string.IsNullOrEmpty(account.RevolutHandle) ? PayoutKind.Revolut
		: !string.IsNullOrEmpty(account.SatispayHandle) ? PayoutKind.Satispay
		: PayoutKind.Bank;

	public static string? HandleOf(PayoutAccountResponse account) =>
		account.PayPalHandle ?? account.RevolutHandle ?? account.SatispayHandle;
}
