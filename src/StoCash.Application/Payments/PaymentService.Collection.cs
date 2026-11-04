using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Payments;

/// <summary>Due dates, and settling a payment by the owner's word.</summary>
public sealed partial class PaymentService
{
	/// <summary>
	/// A request with a due date stays payable until the grace period after
	/// it has run out — reminders need somewhere to point — and never shorter
	/// than an undated request would.
	/// </summary>
	private TimeSpan ExpirationFor(DateOnly? dueDate, DateTimeOffset now)
	{
		var standard = options.Value.Expiration;
		if (dueDate is not { } due)
		{
			return standard;
		}

		var endOfDue = new DateTimeOffset(due.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero);
		var untilGraceEnds = endOfDue + options.Value.OverdueGrace - now;
		return untilGraceEnds > standard ? untilGraceEnds : standard;
	}

	/// <summary>
	/// Paid in cash, or into an account nothing watches. The owner's own
	/// "it was paid" notice is recorded as already sent: telling someone
	/// about the button they just pressed is noise.
	/// </summary>
	public async Task<PaymentReviewOutcome> MarkPaidAsync(
		Guid ownerUserId,
		Guid id,
		CancellationToken cancellationToken = default
	)
	{
		var payment = await dbContext.Payments.SingleOrDefaultAsync(
			candidate => candidate.Id == id && candidate.OwnerUserId == ownerUserId,
			cancellationToken
		);

		if (payment is null)
		{
			return PaymentReviewOutcome.NotFound();
		}

		var now = timeProvider.GetUtcNow();
		if (
			!await dbContext.SaveResolvingConflictsAsync(
				payment,
				() => payment.MarkPaidManually(now),
				cancellationToken
			)
		)
		{
			return PaymentReviewOutcome.NotAwaitingReview(payment);
		}

		// Recorded once the transition is saved: retried with it, the notice
		// would be added once per attempt.
		dbContext.PaymentNotices.Add(PaymentNotice.Record(payment.Id, NoticeKind.OwnerPaid, now));
		await dbContext.SaveChangesAsync(cancellationToken);
		return PaymentReviewOutcome.Applied(payment);
	}

	/// <summary>The emails this payment has caused, oldest first.</summary>
	public async Task<IReadOnlyList<PaymentNotice>> ListNoticesAsync(
		Guid ownerUserId,
		Guid id,
		CancellationToken cancellationToken = default
	)
	{
		var owned = await dbContext.Payments.AnyAsync(
			payment => payment.Id == id && payment.OwnerUserId == ownerUserId,
			cancellationToken
		);

		if (!owned)
		{
			return [];
		}

		var notices = await dbContext
			.PaymentNotices.AsNoTracking()
			.Where(notice => notice.PaymentId == id)
			.ToListAsync(cancellationToken);

		notices.Sort(static (left, right) => left.SentAt.CompareTo(right.SentAt));
		return notices;
	}
}
