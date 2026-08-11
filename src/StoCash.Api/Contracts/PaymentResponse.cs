using StoCash.Domain.Payments;

namespace StoCash.Api.Contracts;

public sealed record PaymentResponse(
	Guid Id,
	string Token,
	decimal Amount,
	string Currency,
	string? ExpectedPayerIban,
	PaymentStatus Status,
	DateTimeOffset CreatedAt,
	DateTimeOffset ExpiresAt,
	DateTimeOffset? PaidAt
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
			payment.PaidAt
		);
}
