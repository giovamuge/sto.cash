using StoCash.Domain.Webhooks;

namespace StoCash.Domain.Payments;

/// <summary>
/// Hosted checkout: where the payer page sends the payer back to the
/// integrator's site — <see cref="SuccessUrl"/> once the transfer is seen,
/// <see cref="CancelUrl"/> before that or when nobody paid. Set once, by the
/// integrator's own credential; nothing on the payer's side can change them,
/// and they decide nothing about the payment.
/// </summary>
public sealed partial class Payment
{
	public const int ReturnUrlMaxLength = 2000;

	public string? SuccessUrl { get; private set; }

	public string? CancelUrl { get; private set; }

	/// <summary>Where the payer page offers to go back to, as the payment stands now.</summary>
	public string? ReturnUrl => Status == PaymentStatus.Paid ? SuccessUrl : CancelUrl;

	private void AttachReturnUrls(PaymentCollection collection)
	{
		SuccessUrl = NormalizeReturnUrl(collection.SuccessUrl);
		CancelUrl = NormalizeReturnUrl(collection.CancelUrl);
	}

	private static string? NormalizeReturnUrl(string? url)
	{
		if (string.IsNullOrWhiteSpace(url))
		{
			return null;
		}

		var normalized = WebhookUrl.Normalize(url, nameof(PaymentCollection));
		return normalized.Length <= ReturnUrlMaxLength
			? normalized
			: throw new ArgumentException(
				$"A return URL is at most {ReturnUrlMaxLength} characters.",
				nameof(PaymentCollection)
			);
	}
}
