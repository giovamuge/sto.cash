using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Webhooks;

/// <summary>
/// Calls the integrators that are owed an event, after the message that
/// caused it has been dealt with — never inside it. A slow or dead
/// destination used to hold a whole batch of mail behind its timeout; now it
/// costs the end of the run, a few callbacks at a time.
///
/// What is owed is on the payment (<see cref="Payment.CallbackAttemptsLeft"/>),
/// queued by the transition that caused it. A delivery that fails leaves it
/// owed, and the next run tries again until the attempts run out; one that
/// succeeds ends it. Each attempt is claimed by saving against the payment's
/// row version before the call goes out, so the API's relay path and the
/// worker, finding the same callback owed, do not both make it.
///
/// Deliveries never fail the run: the payment is paid and saved, and an
/// integrator's server being down is not the mail's problem.
/// </summary>
public sealed class PaymentCallbackDelivery(
	StoCashDbContext dbContext,
	PaymentCallbackNotifier notifier,
	TimeProvider timeProvider,
	ILogger<PaymentCallbackDelivery> logger
)
{
	/// <summary>
	/// The most callbacks one run makes. A run that came upon many dead
	/// destinations would otherwise spend its whole interval waiting on them;
	/// the rest are still owed and go out in the runs after.
	/// </summary>
	public const int MaxPerRun = 20;

	/// <summary>Every event that is owed, oldest first, up to <see cref="MaxPerRun"/>.</summary>
	public async Task<int> DeliverPendingAsync(CancellationToken cancellationToken = default)
	{
		// Test payments' events are delivered like live ones: that is what
		// an integrator builds against.
		var owed = await dbContext
			.AllPayments()
			.AsNoTracking()
			.Where(payment => payment.CallbackAttemptsLeft > 0)
			.OrderBy(payment => payment.CallbackQueuedAt)
			.Select(payment => payment.Id)
			.Take(MaxPerRun)
			.ToListAsync(cancellationToken);

		var delivered = 0;
		foreach (var id in owed)
		{
			if (await DeliverAsync(id, cancellationToken))
			{
				delivered++;
			}
		}

		if (owed.Count > 0)
		{
			logger.LogInformation(
				"Callbacks: {Delivered} of {Owed} owed delivered",
				delivered,
				owed.Count
			);
		}

		return delivered;
	}

	/// <summary>
	/// One payment's callback. False when nothing was delivered: nothing was
	/// owed, another deliverer claimed it first, or the call did not succeed.
	/// </summary>
	public async Task<bool> DeliverAsync(
		Guid paymentId,
		CancellationToken cancellationToken = default
	)
	{
		var payment = await dbContext
			.AllPayments()
			.SingleOrDefaultAsync(candidate => candidate.Id == paymentId, cancellationToken);

		try
		{
			if (payment is null || !payment.ClaimCallbackAttempt())
			{
				return false;
			}

			try
			{
				await dbContext.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException)
			{
				// Someone else changed the row first, and may be calling.
				return false;
			}

			if (!await notifier.NotifyAsync(payment, cancellationToken))
			{
				return false;
			}

			var now = timeProvider.GetUtcNow();
			await dbContext.SaveResolvingConflictsAsync(
				payment,
				() =>
				{
					payment.MarkCallbackNotified(now);
					return true;
				},
				cancellationToken
			);
			return true;
		}
		finally
		{
			// Read for this delivery alone; the run goes on to others.
			if (payment is not null)
			{
				dbContext.Entry(payment).State = EntityState.Detached;
			}
		}
	}
}
