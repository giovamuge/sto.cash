using StoCash.Domain.Codes;

namespace StoCash.Api.Contracts;

/// <summary>Creates a code, or replaces everything the owner edits on one.</summary>
/// <param name="Code">3–20 letters or digits, unique among the owner's codes; stored upper-case.</param>
/// <param name="MaxQuantity">How many units one payer may ask for at once (1–99).</param>
/// <param name="ValidUntil">After this the link stops creating payments. Omit for no end.</param>
/// <param name="MaxPayments">How many payments the link may create in all. Omit for no limit.</param>
public sealed record SavePaymentCodeRequest(
	string Code,
	string Title,
	decimal Amount,
	string Currency,
	Guid? PayoutAccountId = null,
	int MaxQuantity = 1,
	DateTimeOffset? ValidUntil = null,
	int? MaxPayments = null,
	bool IsActive = true
)
{
	public PaymentCodeTerms ToTerms() =>
		new(Title, Amount, Currency, PayoutAccountId, MaxQuantity, ValidUntil, MaxPayments);
}

/// <param name="Availability">Whether the public link creates a payment right now, and if not, why.</param>
public sealed record PaymentCodeResponse(
	Guid Id,
	string Code,
	string Title,
	decimal Amount,
	string Currency,
	Guid? PayoutAccountId,
	int MaxQuantity,
	DateTimeOffset? ValidUntil,
	int? MaxPayments,
	int IssuedCount,
	bool IsActive,
	CodeAvailability Availability,
	DateTimeOffset CreatedAt,
	DateTimeOffset UpdatedAt
)
{
	public static PaymentCodeResponse FromDomain(PaymentCode code, DateTimeOffset now) =>
		new(
			code.Id,
			code.Code,
			code.Title,
			code.Amount,
			code.Currency,
			code.PayoutAccountId,
			code.MaxQuantity,
			code.ValidUntil,
			code.MaxPayments,
			code.IssuedCount,
			code.IsActive,
			code.AvailabilityAt(now),
			code.CreatedAt,
			code.UpdatedAt
		);
}
