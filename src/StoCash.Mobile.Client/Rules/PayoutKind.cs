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
	/// The kind an account presents itself as. A record carrying several is
	/// shown as the transfer it mostly is, since that is the method with the
	/// QR code and the detection.
	/// </summary>
	public static PayoutKind Of(PayoutAccountResponse account) =>
		!string.IsNullOrEmpty(account.Iban) ? PayoutKind.Bank
		: !string.IsNullOrEmpty(account.PayPalHandle) ? PayoutKind.PayPal
		: !string.IsNullOrEmpty(account.RevolutHandle) ? PayoutKind.Revolut
		: PayoutKind.Satispay;

	public static string? HandleOf(PayoutAccountResponse account) =>
		account.PayPalHandle ?? account.RevolutHandle ?? account.SatispayHandle;
}
