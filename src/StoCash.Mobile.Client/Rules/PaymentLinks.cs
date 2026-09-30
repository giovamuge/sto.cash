using System.Globalization;

namespace StoCash.Mobile.Client.Rules;

/// <summary>
/// Links that open a payment app on the payer's side — the same builders as
/// the web console's lib/pay/links.ts. Only PayPal is known to accept an
/// amount in the URL; Revolut and Satispay link to the profile, and the page
/// states the amount beside the button, because a wrong amount-carrying format
/// does not fail — it opens a transfer for the wrong amount.
/// </summary>
public static class PaymentLinks
{
	public static string PayPal(string handle, decimal? amount = null)
	{
		var link = $"https://paypal.me/{Uri.EscapeDataString(handle)}";
		return amount is { } value
			? $"{link}/{value.ToString("0.00", CultureInfo.InvariantCulture)}EUR"
			: link;
	}

	public static string Satispay(string handle) =>
		$"https://www.satispay.com/app/pay/{Uri.EscapeDataString(handle)}";

	public static string Revolut(string handle) =>
		$"https://revolut.me/{Uri.EscapeDataString(handle)}";

	public static string For(PayoutKind kind, string handle, decimal? amount = null) =>
		kind switch
		{
			PayoutKind.PayPal => PayPal(handle, amount),
			PayoutKind.Revolut => Revolut(handle),
			PayoutKind.Satispay => Satispay(handle),
			_ => throw new ArgumentOutOfRangeException(nameof(kind), "A bank has no link."),
		};

	/// <summary>The link without its scheme, for display: "revolut.me/anna".</summary>
	public static string Display(string link) =>
		link.Replace("https://www.", "", StringComparison.Ordinal)
			.Replace("https://", "", StringComparison.Ordinal);
}
