using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Payments;

namespace StoCash.Application.Payments;

/// <summary>Creating a payment at most once per Idempotency-Key.</summary>
public sealed partial class PaymentService
{
	/// <summary>The payment an owner already created with this key, if any.</summary>
	public Task<Payment?> FindByIdempotencyKeyAsync(
		Guid ownerUserId,
		string key,
		CancellationToken cancellationToken = default
	) =>
		dbContext
			.Payments.AsNoTracking()
			.SingleOrDefaultAsync(
				payment => payment.OwnerUserId == ownerUserId && payment.IdempotencyKey == key,
				cancellationToken
			);

	/// <summary>
	/// Saves the new payment, or — when a concurrent request with the same key
	/// saved first and the unique index refused this one — returns that one.
	/// The caller compares fingerprints either way.
	/// </summary>
	private async Task<Payment> SaveIdempotentAsync(
		Payment payment,
		string key,
		CancellationToken cancellationToken
	)
	{
		try
		{
			await dbContext.SaveChangesAsync(cancellationToken);
			return payment;
		}
		catch (DbUpdateException)
		{
			dbContext.Entry(payment).State = EntityState.Detached;
			return await FindByIdempotencyKeyAsync(payment.OwnerUserId, key, cancellationToken)
				?? throw new InvalidOperationException(
					"The payment could not be saved, and none exists under its Idempotency-Key."
				);
		}
	}
}
