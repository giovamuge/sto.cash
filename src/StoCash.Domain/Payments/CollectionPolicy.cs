namespace StoCash.Domain.Payments;

/// <summary>
/// Which email, if any, a payment should cause today — given what has already
/// been sent. Pure: no clock, no database, no sender; the job asks, sends,
/// records, and asks again tomorrow.
///
/// At most one email a day to the payer about a payment. A request sent this
/// morning and a reminder this afternoon would read as a machine that does not
/// know what it said, which is exactly what a payer then learns to ignore. The
/// owner is a different reader: telling them the money arrived never delays
/// the payer's receipt.
/// </summary>
public static class CollectionPolicy
{
	public static NoticeKind? Next(
		Payment payment,
		IReadOnlyList<PaymentNotice> sent,
		DateOnly today,
		CollectionRules rules
	)
	{
		if (!payment.IsCollected)
		{
			return null;
		}

		return payment.Status switch
		{
			PaymentStatus.Paid => AfterPayment(payment, sent, today),
			PaymentStatus.Pending => WhilePending(payment, sent, today, rules),
			_ => null,
		};
	}

	private static NoticeKind? AfterPayment(
		Payment payment,
		IReadOnlyList<PaymentNotice> sent,
		DateOnly today
	)
	{
		// Owner first: it is their money, and their notice never depends on
		// the payer having left an address.
		if (!Has(sent, NoticeKind.OwnerPaid))
		{
			return NoticeKind.OwnerPaid;
		}

		return
			payment.RemindersEnabled && !Has(sent, NoticeKind.Receipt) && !PayerHeardOn(sent, today)
			? NoticeKind.Receipt
			: null;
	}

	private static NoticeKind? WhilePending(
		Payment payment,
		IReadOnlyList<PaymentNotice> sent,
		DateOnly today,
		CollectionRules rules
	)
	{
		if (!payment.RemindersEnabled || PayerHeardOn(sent, today))
		{
			return null;
		}

		if (!Has(sent, NoticeKind.Request))
		{
			return NoticeKind.Request;
		}

		if (payment.DueDate is not { } due)
		{
			return null;
		}

		if (today <= due)
		{
			var reminderDue = today >= due.AddDays(-rules.RemindDaysBefore);
			return reminderDue && !Has(sent, NoticeKind.Reminder) ? NoticeKind.Reminder : null;
		}

		var overdue = Count(sent, NoticeKind.Overdue);
		var last = LastSent(sent);
		var rested = last is null || today >= last.Value.AddDays(rules.OverdueEveryDays);

		if (!rested)
		{
			return null;
		}

		if (overdue < rules.MaxOverdue)
		{
			return NoticeKind.Overdue;
		}

		return Has(sent, NoticeKind.OwnerOverdue) ? null : NoticeKind.OwnerOverdue;
	}

	private static bool Has(IReadOnlyList<PaymentNotice> sent, NoticeKind kind) =>
		Count(sent, kind) > 0;

	private static int Count(IReadOnlyList<PaymentNotice> sent, NoticeKind kind)
	{
		var count = 0;
		foreach (var notice in sent)
		{
			if (notice.Kind == kind)
			{
				count++;
			}
		}
		return count;
	}

	private static bool IsToOwner(NoticeKind kind) =>
		kind is NoticeKind.OwnerPaid or NoticeKind.OwnerOverdue;

	private static bool PayerHeardOn(IReadOnlyList<PaymentNotice> sent, DateOnly day)
	{
		foreach (var notice in sent)
		{
			if (!IsToOwner(notice.Kind) && DateOnly.FromDateTime(notice.SentAt.UtcDateTime) == day)
			{
				return true;
			}
		}
		return false;
	}

	private static DateOnly? LastSent(IReadOnlyList<PaymentNotice> sent)
	{
		DateOnly? last = null;
		foreach (var notice in sent)
		{
			var day = DateOnly.FromDateTime(notice.SentAt.UtcDateTime);
			if (last is null || day > last)
			{
				last = day;
			}
		}
		return last;
	}
}
