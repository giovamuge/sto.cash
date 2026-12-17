using Microsoft.EntityFrameworkCore;
using StoCash.Application.Paging;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Payments;

/// <summary>The owner's ledger, read in pages.</summary>
public sealed partial class PaymentService
{
	/// <summary>
	/// The owner's payments, newest first — the request just created is the one
	/// being looked for. The id breaks ties, so payments created at the same
	/// moment are neither skipped nor repeated between pages.
	/// </summary>
	public Task<Page<Payment>> ListAsync(
		Guid ownerUserId,
		PaymentStatus? status,
		PageRequest page,
		bool test = false,
		CancellationToken cancellationToken = default
	)
	{
		var query = dbContext
			.PaymentsIn(test)
			.AsNoTracking()
			.Where(payment => payment.OwnerUserId == ownerUserId);

		if (status is { } only)
		{
			query = query.Where(payment => payment.Status == only);
		}

		if (page.After is { } cursor)
		{
			var at = cursor.Instant;
			var id = cursor.Id;
			query = query.Where(payment =>
				payment.CreatedAt < at || (payment.CreatedAt == at && payment.Id.CompareTo(id) < 0)
			);
		}

		return query
			.OrderByDescending(payment => payment.CreatedAt)
			.ThenByDescending(payment => payment.Id)
			.ToPageAsync(
				page,
				payment => PageCursor.At(payment.CreatedAt, payment.Id),
				cancellationToken
			);
	}

	/// <summary>
	/// What happened on the payment's public link, newest first; null when the
	/// payment is not the caller's. The owner is part of the lookup, so
	/// someone else's payment reads the same as one that does not exist.
	/// </summary>
	public async Task<Page<PaymentLinkEvent>?> ListActivityAsync(
		Guid ownerUserId,
		Guid id,
		PageRequest page,
		CancellationToken cancellationToken = default
	)
	{
		var owned = await dbContext.Payments.AnyAsync(
			payment => payment.Id == id && payment.OwnerUserId == ownerUserId,
			cancellationToken
		);

		if (!owned)
		{
			return null;
		}

		var query = dbContext.PaymentLinkEvents.AsNoTracking().Where(link => link.PaymentId == id);

		if (page.After is { } cursor)
		{
			var at = cursor.Instant;
			var after = cursor.Id;
			query = query.Where(link =>
				link.OccurredAt < at || (link.OccurredAt == at && link.Id.CompareTo(after) < 0)
			);
		}

		return await query
			.OrderByDescending(link => link.OccurredAt)
			.ThenByDescending(link => link.Id)
			.ToPageAsync(page, link => PageCursor.At(link.OccurredAt, link.Id), cancellationToken);
	}
}
