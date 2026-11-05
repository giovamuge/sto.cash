using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Collections;
using StoCash.Application.Configuration;
using StoCash.Application.Validation;
using StoCash.Domain.Payments;
using StoCash.Domain.Schedules;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Schedules;

/// <summary>
/// Recurring requests, as the owner manages them. Every lookup is scoped to
/// the owner, and one belonging to someone else answers as missing.
/// </summary>
public sealed partial class ScheduleService(
	StoCashDbContext dbContext,
	OccurrenceIssuer issuer,
	TimeProvider timeProvider,
	IOptions<CollectionOptions> options
)
{
	/// <summary>The same, with input a domain guard refuses returned as a result instead of thrown.</summary>
	public Task<Validated<PaymentSchedule>> TryCreateAsync(
		Guid ownerUserId,
		ScheduleTerms terms,
		Frequency frequency,
		int interval,
		DateOnly firstDueDate,
		int? occurrences,
		CancellationToken cancellationToken = default
	) =>
		Validated.RunAsync(() =>
			CreateAsync(
				ownerUserId,
				terms,
				frequency,
				interval,
				firstDueDate,
				occurrences,
				cancellationToken
			)
		);

	/// <summary>
	/// Creates the schedule and, when the first instalment is already within
	/// the issuing window, issues it on the spot — so a monthly rent starting
	/// tomorrow has its link now, not after the next scheduled run.
	/// </summary>
	public async Task<PaymentSchedule> CreateAsync(
		Guid ownerUserId,
		ScheduleTerms terms,
		Frequency frequency,
		int interval,
		DateOnly firstDueDate,
		int? occurrences,
		CancellationToken cancellationToken = default
	)
	{
		var now = timeProvider.GetUtcNow();
		var schedule = PaymentSchedule.Create(
			ownerUserId,
			terms,
			frequency,
			interval,
			firstDueDate,
			occurrences,
			now
		);

		dbContext.PaymentSchedules.Add(schedule);
		await dbContext.SaveChangesAsync(cancellationToken);

		await issuer.IssueDueAsync(
			schedule,
			DateOnly.FromDateTime(now.UtcDateTime),
			options.Value.IssueDaysBefore,
			cancellationToken
		);
		await dbContext.SaveChangesAsync(cancellationToken);

		return schedule;
	}

	public Task<PaymentSchedule?> GetAsync(
		Guid ownerUserId,
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		dbContext.PaymentSchedules.SingleOrDefaultAsync(
			schedule => schedule.Id == id && schedule.OwnerUserId == ownerUserId,
			cancellationToken
		);

	public Task<bool> PauseAsync(
		Guid ownerUserId,
		Guid id,
		CancellationToken cancellationToken = default
	) => ApplyAsync(ownerUserId, id, static (schedule, _) => schedule.Pause(), cancellationToken);

	public Task<bool> ResumeAsync(
		Guid ownerUserId,
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		ApplyAsync(
			ownerUserId,
			id,
			static (schedule, today) => schedule.Resume(today),
			cancellationToken
		);

	/// <summary>Stops future instalments. Ones already issued stay payable.</summary>
	public Task<bool> EndAsync(
		Guid ownerUserId,
		Guid id,
		CancellationToken cancellationToken = default
	) => ApplyAsync(ownerUserId, id, static (schedule, _) => schedule.End(), cancellationToken);

	private async Task<bool> ApplyAsync(
		Guid ownerUserId,
		Guid id,
		Func<PaymentSchedule, DateOnly, bool> transition,
		CancellationToken cancellationToken
	)
	{
		var schedule = await GetAsync(ownerUserId, id, cancellationToken);
		var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

		if (schedule is null || !transition(schedule, today))
		{
			return false;
		}

		await dbContext.SaveChangesAsync(cancellationToken);
		return true;
	}
}
