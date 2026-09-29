using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Domain.Schedules;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Collections;

/// <summary>
/// One pass of collection: issue the instalments that are due, then send
/// every reminder, overdue notice and receipt that is owed today. Knows
/// nothing about when or why it runs — a systemd timer starts it, like the
/// ingestion job.
///
/// Idempotent by construction. What to send is decided from the notice log,
/// and each notice is recorded the moment its email is accepted, so running
/// twice in a row sends nothing the second time and a crash mid-run resends
/// at most the one email in flight.
/// </summary>
public sealed class CollectionRunner(
	StoCashDbContext dbContext,
	OccurrenceIssuer issuer,
	NoticeDispatcher dispatcher,
	TimeProvider timeProvider,
	IOptions<CollectionOptions> options,
	ILogger<CollectionRunner> logger
)
{
	public async Task<CollectionOutcome> RunOnceAsync(CancellationToken cancellationToken = default)
	{
		var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

		var issued = await IssueAsync(today, cancellationToken);
		var (sent, failed) = await dispatcher.DispatchAsync(
			today,
			options.Value.ToRules(),
			options.Value.MaxNoticesPerRun,
			cancellationToken
		);

		logger.LogInformation(
			"Collection run: {Issued} instalment(s) issued, {Sent} email(s) sent, {Failed} failed",
			issued,
			sent,
			failed
		);

		return new CollectionOutcome(issued, sent, failed);
	}

	private async Task<int> IssueAsync(DateOnly today, CancellationToken cancellationToken)
	{
		var schedules = await dbContext
			.PaymentSchedules.Where(schedule => schedule.Status == ScheduleStatus.Active)
			.ToListAsync(cancellationToken);

		var issued = 0;
		foreach (var schedule in schedules)
		{
			issued += await issuer.IssueDueAsync(
				schedule,
				today,
				options.Value.IssueDaysBefore,
				cancellationToken
			);
		}

		// A schedule that ended without issuing (its last occurrence was taken
		// on an earlier run) still has its new status to save.
		await dbContext.SaveChangesAsync(cancellationToken);
		return issued;
	}
}
