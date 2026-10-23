using StoCash.Domain.Schedules;

namespace StoCash.Mobile.Client.Contracts;

public sealed record CreateScheduleRequest(
	decimal Amount,
	string Currency,
	Frequency Frequency,
	DateOnly FirstDueDate,
	int Interval = 1,
	int? Occurrences = null,
	string? Description = null,
	string? PayerName = null,
	string? PayerEmail = null,
	Guid? PayoutAccountId = null,
	string? ExpectedPayerIban = null
);

public sealed record ScheduleResponse(
	Guid Id,
	decimal Amount,
	string Currency,
	string? Description,
	string? PayerName,
	string? PayerEmail,
	Guid? PayoutAccountId,
	Frequency Frequency,
	int Interval,
	DateOnly FirstDueDate,
	int? Occurrences,
	int GeneratedCount,
	DateOnly? NextDueDate,
	ScheduleStatus Status,
	DateTimeOffset CreatedAt
);
