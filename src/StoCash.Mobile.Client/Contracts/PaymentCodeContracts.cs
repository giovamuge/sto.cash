using StoCash.Domain.Codes;

namespace StoCash.Mobile.Client.Contracts;

/// <summary>One kind of order, priced by its owner; its link is /{slug}/{code}.</summary>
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
);

/// <summary>Creating a code, or replacing everything on one.</summary>
public sealed record SavePaymentCodeRequest(
	string Code,
	string Title,
	decimal Amount,
	string Currency,
	Guid? PayoutAccountId,
	int MaxQuantity = 1,
	DateTimeOffset? ValidUntil = null,
	int? MaxPayments = null,
	bool IsActive = true
);
