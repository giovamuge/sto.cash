using Microsoft.EntityFrameworkCore;
using StoCash.Application.Paging;
using StoCash.Domain.Payments;
using StoCash.Domain.Schedules;

namespace StoCash.Application.Schedules;

/// <summary>A schedule's lists, read in pages.</summary>
public sealed partial class ScheduleService
{
	/// <summary>The owner's schedules, newest first.</summary>
	public Task<Page<PaymentSchedule>> ListAsync(
		Guid ownerUserId,
		PageRequest page = default,
		CancellationToken cancellationToken = default
	)
	{
		var query = dbContext
			.PaymentSchedules.AsNoTracking()
			.Where(schedule => schedule.OwnerUserId == ownerUserId);

		if (page.After is { } cursor)
		{
			var at = cursor.Instant;
			var after = cursor.Id;
			query = query.Where(schedule =>
				schedule.CreatedAt < at
				|| (schedule.CreatedAt == at && schedule.Id.CompareTo(after) < 0)
			);
		}

		return query
			.OrderByDescending(schedule => schedule.CreatedAt)
			.ThenByDescending(schedule => schedule.Id)
			.ToPageAsync(
				page,
				schedule => PageCursor.At(schedule.CreatedAt, schedule.Id),
				cancellationToken
			);
	}

	/// <summary>
	/// The instalments issued so far, most recent due date first. An instalment
	/// with no due date comes last, and the id keeps instalments due the same
	/// day in a fixed order from one page to the next.
	/// </summary>
	public Task<Page<Payment>> ListOccurrencesAsync(
		Guid ownerUserId,
		Guid id,
		PageRequest page = default,
		CancellationToken cancellationToken = default
	)
	{
		var query = dbContext
			.Payments.AsNoTracking()
			.Where(payment => payment.ScheduleId == id && payment.OwnerUserId == ownerUserId);

		if (page.After is { } cursor)
		{
			var after = cursor.Id;
			if (cursor.IsUndated)
			{
				query = query.Where(payment =>
					payment.DueDate == null && payment.Id.CompareTo(after) < 0
				);
			}
			else
			{
				var day = cursor.Day;
				query = query.Where(payment =>
					payment.DueDate == null
					|| payment.DueDate < day
					|| (payment.DueDate == day && payment.Id.CompareTo(after) < 0)
				);
			}
		}

		return query
			.OrderByDescending(payment => payment.DueDate)
			.ThenByDescending(payment => payment.Id)
			.ToPageAsync(
				page,
				payment =>
					payment.DueDate is { } due
						? PageCursor.On(due, payment.Id)
						: PageCursor.Undated(payment.Id),
				cancellationToken
			);
	}
}
