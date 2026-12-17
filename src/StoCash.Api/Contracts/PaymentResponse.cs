using StoCash.Domain.Payments;

namespace StoCash.Api.Contracts;

/// <param name="CallbackUrl">
/// The URL registered at creation, with its placeholders still unexpanded —
/// it is echoed as configured, not as called.
/// </param>
/// <param name="Evidence">What proved the settlement (Email, Bank, Manual); null until Paid.</param>
/// <param name="Livemode">False for a test payment, created with a test-mode key.</param>
/// <param name="CallbackNotifiedAt">
/// When the callback last succeeded. Null means it was never registered, or
/// the destination did not answer. It deliberately says nothing about whether
/// the payment was reconciled — see <see cref="Status"/> for that.
/// </param>
public sealed record PaymentResponse(
	Guid Id,
	string Token,
	decimal Amount,
	string Currency,
	string? ExpectedPayerIban,
	PaymentStatus Status,
	DateTimeOffset CreatedAt,
	DateTimeOffset ExpiresAt,
	DateTimeOffset? PaidAt,
	string? CallbackUrl,
	DateTimeOffset? CallbackNotifiedAt,
	Guid? PayoutAccountId,
	string? PayerName,
	string? Description,
	DateOnly? DueDate,
	string? PayerEmail,
	bool RemindersEnabled,
	Guid? ScheduleId,
	Guid? PaymentCodeId,
	string? Reference,
	IReadOnlyDictionary<string, string>? Metadata,
	bool Livemode,
	SettlementEvidence? Evidence,
	string? SuccessUrl,
	string? CancelUrl
)
{
	public static PaymentResponse FromDomain(Payment payment) =>
		new(
			payment.Id,
			payment.Token,
			payment.Amount,
			payment.Currency,
			payment.ExpectedPayerIban,
			payment.Status,
			payment.CreatedAt,
			payment.ExpiresAt,
			payment.PaidAt,
			payment.CallbackUrl,
			payment.CallbackNotifiedAt,
			payment.PayoutAccountId,
			payment.PayerName,
			payment.Description,
			payment.DueDate,
			payment.PayerEmail,
			payment.RemindersEnabled,
			payment.ScheduleId,
			payment.PaymentCodeId,
			payment.Reference,
			payment.Metadata,
			!payment.IsTest,
			payment.Evidence,
			payment.SuccessUrl,
			payment.CancelUrl
		);
}
