using System.Globalization;

namespace StoCash.Domain.Payouts;

/// <summary>
/// Links that open a payment app on the payer's side — the same builders as
/// the web console's lib/pay/links.ts, here once for the API and the phone.
/// Only PayPal is known to accept an amount in the URL; Revolut and Satispay
/// link to the profile, because a wrong amount-carrying format does not fail —
/// it opens a transfer for the wrong amount.
/// </summary>
public static class PayoutLinks
{
	/// <summary>
	/// With the request's own currency: PayPal reads the code after the
	/// amount, and a fixed EUR opened a USD request for the same number in
	/// euros.
	/// </summary>
	public static string PayPal(string handle, decimal? amount = null, string currency = "EUR")
	{
		var link = $"https://paypal.me/{Uri.EscapeDataString(handle)}";
		return amount is { } value
			? $"{link}/{value.ToString("0.00", CultureInfo.InvariantCulture)}{currency.ToUpperInvariant()}"
			: link;
	}

	public static string Satispay(string handle) =>
		$"https://www.satispay.com/app/pay/{Uri.EscapeDataString(handle)}";

	public static string Revolut(string handle) =>
		$"https://revolut.me/{Uri.EscapeDataString(handle)}";
}
