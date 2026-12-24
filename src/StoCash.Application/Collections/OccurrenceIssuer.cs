using StoCash.Application.Payments;
using StoCash.Application.Plans;
using StoCash.Domain.Payments;
using StoCash.Domain.Schedules;

namespace StoCash.Application.Collections;

/// <summary>
/// Turns a schedule's due occurrences into payments. Each is an ordinary
/// request with its own token and a copy of the schedule's terms, created a
/// few days before it falls due so its request email arrives in time.
/// </summary>
public sealed class OccurrenceIssuer(PaymentService payments, PlanService plans)
{
	/// <summary>
	/// A bound, not a target: a schedule that has fallen far behind — the
	/// service was down for weeks — catches up over a few runs.
	/// </summary>
	private const int MaxPerSchedule = 12;

	public async Task<int> IssueDueAsync(
		PaymentSchedule schedule,
		DateOnly today,
		int issueDaysBefore,
		CancellationToken cancellationToken
	)
	{
		// An owner whose plan has used this month's requests gets the rest of
		// the occurrences next month, when the catch-up above issues them.
		var left = await plans.PaymentsLeftAsync(schedule.OwnerUserId, cancellationToken);
		var bound = Math.Min(MaxPerSchedule, left ?? MaxPerSchedule);

		var issued = 0;
		while (issued < bound && schedule.TryTakeNext(today, issueDaysBefore, out var due))
		{
			// PaymentService saves, and the schedule is tracked by the same
			// context, so the occurrence and the counter land together.
			await payments.CreateAsync(
				schedule.OwnerUserId,
				schedule.Amount,
				schedule.Currency,
				schedule.ExpectedPayerIban,
				payoutAccountId: schedule.PayoutAccountId,
				payerName: schedule.PayerName,
				description: schedule.Description,
				collection: new PaymentCollection(due, schedule.PayerEmail, true, schedule.Id),
				cancellationToken: cancellationToken
			);
			issued++;
		}

		return issued;
	}
}
