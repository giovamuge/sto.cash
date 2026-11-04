using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;
using StoCash.Application.Reconciliation;
using StoCash.Domain.Mailboxes;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Mailboxes;

/// <summary>
/// The owner's view of what reached their ingest address: Google's
/// confirmation they need to click, the self-test, and every notification with
/// what StoCash made of it. It turns "why was my payment not recognised?" from
/// a support question into something the owner can see.
///
/// What is kept is decided by <see cref="InboxEntry"/>: only a provider message
/// keeps its body, and everything expires. Expired entries are purged whenever
/// a message is recorded rather than on a timer — mail arrives all the time on
/// a live instance, and the purge is one indexed delete.
/// </summary>
public sealed partial class MailboxInbox(
	StoCashDbContext dbContext,
	TimeProvider timeProvider,
	IOptions<IngestOptions> options
)
{
	public const int PageSize = 50;

	public async Task RecordAsync(
		EmailMessage message,
		Guid connectedMailboxId,
		Guid ownerUserId,
		InboxEntryKind kind,
		string? outcome = null,
		Guid? paymentId = null,
		Guid? notificationSourceId = null,
		CancellationToken cancellationToken = default
	)
	{
		var now = timeProvider.GetUtcNow();
		await PurgeAsync(now, cancellationToken);

		var key = MessageKeyOf(message);
		Task<InboxEntry?> FindAsync(CancellationToken token) =>
			dbContext.InboxEntries.SingleOrDefaultAsync(
				candidate =>
					candidate.ConnectedMailboxId == connectedMailboxId
					&& candidate.MessageKey == key,
				token
			);

		var entry = await FindAsync(cancellationToken);
		if (entry is not null)
		{
			Update(entry);
			await dbContext.SaveChangesAsync(cancellationToken);
			return;
		}

		entry = InboxEntry.Record(
			connectedMailboxId,
			ownerUserId,
			key,
			message.From,
			message.Subject,
			message.ReceivedAt,
			now + options.Value.InboxRetention
		);
		Update(entry);
		dbContext.InboxEntries.Add(entry);
		try
		{
			await dbContext.SaveChangesAsync(cancellationToken);
		}
		catch (DbUpdateException ex) when (ex.IsUniqueViolation())
		{
			// A relay retry recorded the same message while this attempt was
			// running: the (mailbox, key) index keeps one entry, and this
			// attempt updates it instead.
			dbContext.Entry(entry).State = EntityState.Detached;
			var recorded = await FindAsync(cancellationToken);
			if (recorded is null)
			{
				throw;
			}

			Update(recorded);
			await dbContext.SaveChangesAsync(cancellationToken);
		}

		void Update(InboxEntry target)
		{
			target.Classify(kind, outcome, paymentId, notificationSourceId);
			target.TryKeepBody(message.Body, now + options.Value.InboxBodyRetention);
		}
	}

	/// <summary>
	/// Records what ingestion made of a message, when it is attributed to a
	/// mailbox. SelfHosted has no ingest address, so nothing is recorded there.
	/// </summary>
	/// <param name="notificationSourceId">
	/// The source the sender matched, or null for a sender the owner never
	/// configured.
	/// </param>
	public Task RecordAsync(
		EmailMessage message,
		MessageAttribution attribution,
		InboxEntryKind kind,
		ReconciliationResult? result,
		Guid? notificationSourceId = null,
		CancellationToken cancellationToken = default
	) =>
		attribution is { ConnectedMailboxId: { } mailboxId, OwnerUserId: { } ownerUserId }
			? RecordAsync(
				message,
				mailboxId,
				ownerUserId,
				kind,
				result?.Outcome.ToString(),
				result?.PaymentId,
				notificationSourceId,
				cancellationToken
			)
			: Task.CompletedTask;

	/// <summary>The newest entries of one of the owner's mailboxes, unexpired.</summary>
	public async Task<IReadOnlyList<InboxEntry>> ListAsync(
		Guid ownerUserId,
		Guid connectedMailboxId,
		CancellationToken cancellationToken = default
	)
	{
		var now = timeProvider.GetUtcNow();

		return await dbContext
			.InboxEntries.Where(entry =>
				entry.OwnerUserId == ownerUserId
				&& entry.ConnectedMailboxId == connectedMailboxId
				&& entry.ExpiresAt > now
			)
			.OrderByDescending(entry => entry.ReceivedAt)
			.Take(PageSize)
			.AsNoTracking()
			.ToListAsync(cancellationToken);
	}
}
