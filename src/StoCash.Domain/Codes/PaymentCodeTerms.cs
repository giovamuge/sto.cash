namespace StoCash.Domain.Codes;

/// <summary>What a payment code asks for, as the owner edits it.</summary>
/// <param name="MaxQuantity">How many units one payer may ask for at once (1–99).</param>
/// <param name="ValidUntil">After this, the link stops creating payments. Null: no end.</param>
/// <param name="MaxPayments">How many payments the code may create in all. Null: no limit.</param>
public sealed record PaymentCodeTerms(
	string Title,
	decimal Amount,
	string Currency,
	Guid? PayoutAccountId = null,
	int MaxQuantity = 1,
	DateTimeOffset? ValidUntil = null,
	int? MaxPayments = null
);
