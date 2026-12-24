using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Payments;

/// <summary>Reading one payment.</summary>
public sealed partial class PaymentService
{
	/// <summary>
	/// The owner is part of the lookup, so a payment that belongs to someone
	/// else reads as "not found" — and so does a payment of the other mode
	/// (<paramref name="test"/>: a test key reads test payments only).
	/// </summary>
	public Task<Payment?> GetAsync(
		Guid ownerUserId,
		Guid id,
		bool test = false,
		CancellationToken cancellationToken = default
	) =>
		dbContext
			.PaymentsIn(test)
			.AsNoTracking()
			.SingleOrDefaultAsync(
				payment => payment.Id == id && payment.OwnerUserId == ownerUserId,
				cancellationToken
			);
}
