using StoCash.Domain.Payments;

namespace StoCash.Domain.Webhooks;

/// <summary>
/// The values a callback URL may interpolate, and the only ones. Keeping the
/// list here — rather than building a dictionary at the call site — is what
/// makes it a documented contract an integrator can rely on instead of
/// whatever the notifier happened to pass that day.
/// </summary>
public static class PaymentCallbackPlaceholders
{
	public const string PaymentId = "paymentId";
	public const string Token = "token";
	public const string Amount = "amount";
	public const string Currency = "currency";
	public const string Status = "status";
	public const string PaidAt = "paidAt";
	public const string OwnerUserId = "ownerUserId";
	public const string Event = "event";

	/// <summary>
	/// Amounts use invariant formatting and timestamps round-trip UTC, so a
	/// receiver parses the same shape regardless of where StoCash runs.
	/// </summary>
	public static IReadOnlyDictionary<string, string?> For(Payment payment) =>
		new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
		{
			[PaymentId] = payment.Id.ToString(),
			[Token] = payment.Token,
			[Amount] = payment.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture),
			[Currency] = payment.Currency,
			[Status] = payment.Status.ToString(),
			[PaidAt] = payment.PaidAt?.ToUniversalTime().ToString("O"),
			[OwnerUserId] = payment.OwnerUserId.ToString(),
			[Event] = payment.CallbackEvent is { } type ? PaymentEventNames.Of(type) : null,
		};
}
