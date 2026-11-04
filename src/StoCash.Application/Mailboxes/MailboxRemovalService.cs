using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Mailboxes;
using StoCash.Domain.Payouts;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Mailboxes;

/// <summary>
/// Taking a bank off a mailbox, or a forwarding mailbox off an account. The
/// accounts that pointed at a removed source are left watched by nothing.
///
/// Neither touches the owner's own mailbox: StoCash cannot delete the filter
/// or the forwarding address there, so the client tells the owner to. Mail
/// that keeps arriving afterwards is simply not attributed. Payments already
/// recorded stay. A directly connected mailbox is not removed here: its grant
/// has to be revoked at Google first, which is what disconnecting it does.
/// </summary>
public sealed class MailboxRemovalService(StoCashDbContext dbContext)
{
	public Task<bool> RemoveSourceAsync(
		Guid ownerUserId,
		Guid sourceId,
		CancellationToken cancellationToken = default
	) => RemoveSourceAsync(ownerUserId, sourceId, onlyIfUnwatched: false, cancellationToken);

	/// <summary>
	/// Removes a source once no account points at it any more — checked inside
	/// the removal's own transaction, so an account starting to watch it at
	/// that moment never ends up pointing at a source that is gone.
	/// </summary>
	public Task<bool> RemoveSourceIfUnwatchedAsync(
		Guid ownerUserId,
		Guid sourceId,
		CancellationToken cancellationToken = default
	) => RemoveSourceAsync(ownerUserId, sourceId, onlyIfUnwatched: true, cancellationToken);

	private async Task<bool> RemoveSourceAsync(
		Guid ownerUserId,
		Guid sourceId,
		bool onlyIfUnwatched,
		CancellationToken cancellationToken
	)
	{
		await using var transaction = await dbContext.Database.BeginTransactionAsync(
			cancellationToken
		);

		if (
			onlyIfUnwatched
			&& await dbContext.PayoutAccounts.AnyAsync(
				account => account.NotificationSourceId == sourceId,
				cancellationToken
			)
		)
		{
			return false;
		}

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
		if (removed > 0)
		{
			await UnwatchAsync(
				account => account.NotificationSourceId == sourceId,
				cancellationToken
			);
		}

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
		await UnwatchAsync(
			account => sources.Any(source => source.Id == account.NotificationSourceId),
			cancellationToken
		);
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

	private Task UnwatchAsync(
		Expression<Func<PayoutAccount, bool>> predicate,
		CancellationToken cancellationToken
	) =>
		dbContext
			.PayoutAccounts.Where(predicate)
			.ExecuteUpdateAsync(
				setters =>
					setters.SetProperty(account => account.NotificationSourceId, (Guid?)null),
				cancellationToken
			);
}
