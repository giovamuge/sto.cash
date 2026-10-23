namespace StoCash.Domain.Schedules;

/// <summary>What every occurrence of a schedule asks for, as one value.</summary>
public sealed record ScheduleTerms(
	decimal Amount,
	string Currency,
	string? Description = null,
	string? PayerName = null,
	string? PayerEmail = null,
	Guid? PayoutAccountId = null,
	string? ExpectedPayerIban = null
);
