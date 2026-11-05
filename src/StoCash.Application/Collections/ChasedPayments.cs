using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Collections;

/// <summary>
/// The payments that can still cause an email: pending ones with reminders
/// on, and paid ones whose closing notices have not all gone out. A paid
/// payment drops out for good once they have, so the set follows what is
/// being chased rather than growing with history. Translated to one SQL
/// query, the notice checks as correlated subqueries. A pending payment past
/// its deadline is not chased: nobody can pay it any more. Read without
/// tracking: the job reads these payments to decide what to send and changes
/// none of them.
/// </summary>
internal static class ChasedPayments
{
	public static Task<List<Payment>> LoadAsync(
		StoCashDbContext dbContext,
		DateTimeOffset now,
		CancellationToken cancellationToken
	) =>
		dbContext
			.Payments.AsNoTracking()
			.Where(payment =>
				(
					payment.Status == PaymentStatus.Pending
					&& payment.RemindersEnabled
					&& payment.ExpiresAt >= now
				)
				|| (
					payment.Status == PaymentStatus.Paid
					&& (
						payment.RemindersEnabled
						|| payment.DueDate != null
						|| payment.ScheduleId != null
					)
					&& (
						!dbContext.PaymentNotices.Any(notice =>
							notice.PaymentId == payment.Id && notice.Kind == NoticeKind.OwnerPaid
						)
						|| (
							payment.RemindersEnabled
							&& !dbContext.PaymentNotices.Any(notice =>
								notice.PaymentId == payment.Id && notice.Kind == NoticeKind.Receipt
							)
						)
					)
				)
			)
			.ToListAsync(cancellationToken);
}
