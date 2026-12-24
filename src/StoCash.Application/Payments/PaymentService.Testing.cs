using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Payments;

/// <summary>Choosing a test payment's outcome, which no bank ever will.</summary>
public sealed partial class PaymentService
{
	/// <summary>
	/// NotFound for anything but one of the owner's test payments — a live
	/// payment's outcome is the bank's, so it cannot even be found here;
	/// NotAwaitingReview when the payment cannot reach that outcome from where
	/// it is; otherwise Applied, with its event queued.
	/// </summary>
	public async Task<PaymentReviewOutcome> SimulateAsync(
		Guid ownerUserId,
		Guid id,
		PaymentEventType outcome,
		CancellationToken cancellationToken = default
	)
	{
		var payment = await dbContext
			.PaymentsIn(test: true)
			.SingleOrDefaultAsync(
				candidate => candidate.Id == id && candidate.OwnerUserId == ownerUserId,
				cancellationToken
			);

		if (payment is null)
		{
			return PaymentReviewOutcome.NotFound();
		}

		var now = timeProvider.GetUtcNow();
		var moved = await dbContext.SaveResolvingConflictsAsync(
			payment,
			() => payment.Simulate(outcome, now),
			cancellationToken
		);

		return moved
			? PaymentReviewOutcome.Applied(payment)
			: PaymentReviewOutcome.NotAwaitingReview(payment);
	}
}
