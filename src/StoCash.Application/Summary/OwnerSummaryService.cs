using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Summary;

/// <summary>
/// Counts, in the database, what a client used to download whole lists to
/// count or add up. Everything is the caller's own.
/// </summary>
public sealed class OwnerSummaryService(StoCashDbContext dbContext, TimeProvider timeProvider)
{
	/// <summary>How far back "collected" looks.</summary>
	public static readonly TimeSpan CollectedWindow = TimeSpan.FromDays(30);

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

		var since = timeProvider.GetUtcNow() - CollectedWindow;

		return new OwnerSummary(
			byStatus,
			await dbContext.PayoutAccounts.CountAsync(
				account => account.OwnerUserId == ownerUserId,
				cancellationToken
			),
			await dbContext.ConnectedMailboxes.CountAsync(
				mailbox => mailbox.OwnerUserId == ownerUserId,
				cancellationToken
			),
			await TotalsAsync(
				payment =>
					payment.OwnerUserId == ownerUserId && payment.Status == PaymentStatus.Pending,
				cancellationToken
			),
			await TotalsAsync(
				payment =>
					payment.OwnerUserId == ownerUserId
					&& payment.Status == PaymentStatus.Paid
					&& payment.PaidAt >= since,
				cancellationToken
			),
			since
		);
	}

	/// <summary>
	/// Summed in the database, one row per currency. Largest first, so a client
	/// that shows one currency shows the one most is owed in.
	/// </summary>
	private async Task<IReadOnlyList<CurrencyTotal>> TotalsAsync(
		Expression<Func<Payment, bool>> where,
		CancellationToken cancellationToken
	)
	{
		var rows = await dbContext
			.Payments.AsNoTracking()
			.Where(where)
			.GroupBy(payment => payment.Currency)
			.Select(group => new
			{
				Currency = group.Key,
				Amount = group.Sum(payment => payment.Amount),
				Count = group.Count(),
			})
			.ToListAsync(cancellationToken);

		return
		[
			.. rows.Select(row => new CurrencyTotal(row.Currency, row.Amount, row.Count))
				.OrderByDescending(total => total.Count)
				.ThenBy(total => total.Currency, StringComparer.Ordinal),
		];
	}
}
