using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Payments;

namespace StoCash.Application.Payments;

/// <summary>Reading one payment.</summary>
public sealed partial class PaymentService
{
	/// <summary>
	/// The owner is part of the lookup, so a payment that belongs to someone
	/// else reads as "not found".
	/// </summary>
	public Task<Payment?> GetAsync(
		Guid ownerUserId,
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		dbContext
			.Payments.AsNoTracking()
			.SingleOrDefaultAsync(
				payment => payment.Id == id && payment.OwnerUserId == ownerUserId,
				cancellationToken
			);
}
