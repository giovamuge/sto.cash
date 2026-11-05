using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Notifications;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.NotificationSources;

/// <summary>
/// Reading the owner's notification sources. The owner is part of every query,
/// so someone else's source reads as "not found".
/// </summary>
public sealed class NotificationSourceQueries(StoCashDbContext dbContext)
{
	/// <summary>Every source the owner has, oldest first.</summary>
	public async Task<IReadOnlyList<NotificationSource>> ListAsync(
		Guid ownerUserId,
		CancellationToken cancellationToken = default
	) =>
		await dbContext
			.NotificationSources.AsNoTracking()
			.Where(source => source.OwnerUserId == ownerUserId)
			.OrderBy(source => source.CreatedAt)
			.ThenBy(source => source.Id)
			.ToListAsync(cancellationToken);

	/// <summary>The sources on one of the owner's mailboxes, in the order the banks were added.</summary>
	public async Task<IReadOnlyList<NotificationSource>> ListForMailboxAsync(
		Guid ownerUserId,
		Guid connectedMailboxId,
		CancellationToken cancellationToken = default
	) =>
		await dbContext
			.NotificationSources.AsNoTracking()
			.Where(source =>
				source.ConnectedMailboxId == connectedMailboxId && source.OwnerUserId == ownerUserId
			)
			.OrderBy(source => source.CreatedAt)
			.ThenBy(source => source.Id)
			.ToListAsync(cancellationToken);

	public Task<NotificationSource?> GetAsync(
		Guid ownerUserId,
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		dbContext
			.NotificationSources.AsNoTracking()
			.SingleOrDefaultAsync(
				source => source.Id == id && source.OwnerUserId == ownerUserId,
				cancellationToken
			);
}
