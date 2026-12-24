using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Codes;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Codes;

// Saving the payment and the code's count together, and losing a race for a reference gracefully.
public sealed partial class PaymentCodeCheckout
{
	/// <summary>The code counts the payment and the payment is saved in one write, or neither.</summary>
	private async Task<CodeCheckoutResult> IssueAsync(
		PaymentCode paymentCode,
		Payment payment,
		DateTimeOffset now,
		CancellationToken cancellationToken
	)
	{
		try
		{
			var issued = await dbContext.SaveResolvingConflictsAsync(
				paymentCode,
				() =>
				{
					var counted = paymentCode.TryIssue(now);
					if (!counted)
					{
						dbContext.Entry(payment).State = EntityState.Detached;
					}

					return counted;
				},
				cancellationToken
			);

			return issued
				? new CodeCheckoutResult(CodeCheckoutStatus.Ready, payment)
				: new CodeCheckoutResult(
					CodeCheckoutStatus.Unavailable,
					Availability: paymentCode.AvailabilityAt(now)
				);
		}
		catch (DbUpdateException) when (payment.Reference is { } reference)
		{
			// Another request for the same reference won the unique index.
			dbContext.ChangeTracker.Clear();
			var winner = await FindByReferenceAsync(paymentCode.Id, reference, cancellationToken);
			return winner is null
				? throw new InvalidOperationException(
					"A payment code save failed for another reason."
				)
				: new CodeCheckoutResult(CodeCheckoutStatus.Ready, winner);
		}
	}
}
