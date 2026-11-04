using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Summary;

/// <summary>
/// Counts, in the database, what a client used to download whole lists to
/// count. Everything is the caller's own.
/// </summary>
public sealed class OwnerSummaryService(StoCashDbContext dbContext)
{
	public async Task<OwnerSummary> GetAsync(
		Guid ownerUserId,
		CancellationToken cancellationToken = default
	)
	{
		var counted = await dbContext
			.Payments.AsNoTracking()
			.Where(payment => payment.OwnerUserId == ownerUserId)
			.GroupBy(payment => payment.Status)
			.Select(group => new { Status = group.Key, Count = group.Count() })
			.ToListAsync(cancellationToken);

		var byStatus = Enum.GetValues<PaymentStatus>().ToDictionary(status => status, _ => 0);
		foreach (var status in counted)
		{
			byStatus[status.Status] = status.Count;
		}

		return new OwnerSummary(
			byStatus,
			await dbContext.PayoutAccounts.CountAsync(
				account => account.OwnerUserId == ownerUserId,
				cancellationToken
			),
			await dbContext.ConnectedMailboxes.CountAsync(
				mailbox => mailbox.OwnerUserId == ownerUserId,
				cancellationToken
			)
		);
	}
}
