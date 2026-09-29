using StoCash.Domain.Schedules;

namespace StoCash.Api.Contracts;

/// <param name="FirstDueDate">When the first instalment falls due.</param>
/// <param name="Interval">Every how many weeks, months or years (1–12).</param>
/// <param name="Occurrences">How many instalments in all; omit to run until cancelled.</param>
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
)
{
	public ScheduleTerms ToTerms() =>
		new(
			Amount,
			Currency,
			Description,
			PayerName,
			PayerEmail,
			PayoutAccountId,
			ExpectedPayerIban
		);
}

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
)
{
	public static ScheduleResponse FromDomain(PaymentSchedule schedule) =>
		new(
			schedule.Id,
			schedule.Amount,
			schedule.Currency,
			schedule.Description,
			schedule.PayerName,
			schedule.PayerEmail,
			schedule.PayoutAccountId,
			schedule.Frequency,
			schedule.Interval,
			schedule.FirstDueDate,
			schedule.Occurrences,
			schedule.GeneratedCount,
			// Nothing is next once it has ended.
			schedule.Status == ScheduleStatus.Ended
				? null
				: schedule.NextDueDate,
			schedule.Status,
			schedule.CreatedAt
		);
}
