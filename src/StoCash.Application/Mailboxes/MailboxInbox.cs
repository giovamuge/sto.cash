using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;
using StoCash.Application.Paging;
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
/// keeps its body, and everything expires. Expired entries are purged by
/// <see cref="PurgeExpiredAsync"/>, once per ingestion run or relayed message
/// — not per recorded message, which in a batch is the same delete repeated —
/// and never on a timer inside the application.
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
}
