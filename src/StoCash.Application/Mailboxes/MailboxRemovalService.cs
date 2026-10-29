using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Mailboxes;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Mailboxes;

/// <summary>
/// Taking a bank off a mailbox, or a forwarding mailbox off an account.
///
/// Neither touches the owner's own mailbox: StoCash cannot delete the filter
/// or the forwarding address there, so the client tells the owner to. Mail
/// that keeps arriving afterwards is simply not attributed — a removed
/// mailbox's address resolves to nobody, a removed bank's sender to no source.
/// Payments already recorded stay; they are the owner's records, not the
/// mailbox's.
///
/// A directly connected mailbox is not removed here: its grant has to be
/// revoked at Google first, which is what disconnecting it does.
/// </summary>
public sealed class MailboxRemovalService(StoCashDbContext dbContext)
{
	public async Task<bool> RemoveSourceAsync(
		Guid ownerUserId,
		Guid sourceId,
		CancellationToken cancellationToken = default
	)
	{
		await using var transaction = await dbContext.Database.BeginTransactionAsync(
			cancellationToken
		);

		await dbContext
			.ExtractionTemplates.Where(template =>
				template.NotificationSourceId == sourceId
				&& dbContext.NotificationSources.Any(source =>
					source.Id == sourceId && source.OwnerUserId == ownerUserId
				)
			)
			.ExecuteDeleteAsync(cancellationToken);
		var removed = await dbContext
			.NotificationSources.Where(source =>
				source.Id == sourceId && source.OwnerUserId == ownerUserId
			)
			.ExecuteDeleteAsync(cancellationToken);

		await transaction.CommitAsync(cancellationToken);
		return removed > 0;
	}

	public async Task<MailboxRemoval> RemoveMailboxAsync(
		Guid ownerUserId,
		Guid mailboxId,
		CancellationToken cancellationToken = default
	)
	{
		var mailbox = await dbContext
			.ConnectedMailboxes.AsNoTracking()
			.SingleOrDefaultAsync(
				candidate => candidate.Id == mailboxId && candidate.OwnerUserId == ownerUserId,
				cancellationToken
			);

		if (mailbox is null)
		{
			return MailboxRemoval.NotFound;
		}

		if (mailbox.Method == MailboxMethod.Direct)
		{
			return MailboxRemoval.DirectConnection;
		}

		var sources = dbContext.NotificationSources.Where(source =>
			source.ConnectedMailboxId == mailboxId
		);

		await using var transaction = await dbContext.Database.BeginTransactionAsync(
			cancellationToken
		);

		await dbContext
			.ExtractionTemplates.Where(template =>
				sources.Any(source => source.Id == template.NotificationSourceId)
			)
			.ExecuteDeleteAsync(cancellationToken);
		await sources.ExecuteDeleteAsync(cancellationToken);
		await dbContext
			.InboxEntries.Where(entry => entry.ConnectedMailboxId == mailboxId)
			.ExecuteDeleteAsync(cancellationToken);
		await dbContext
			.ConnectedMailboxes.Where(candidate => candidate.Id == mailboxId)
			.ExecuteDeleteAsync(cancellationToken);

		await transaction.CommitAsync(cancellationToken);
		return MailboxRemoval.Removed;
	}
}
