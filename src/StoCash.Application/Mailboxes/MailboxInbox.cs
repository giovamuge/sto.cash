using System.Security.Cryptography;
using System.Text;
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
public sealed class MailboxInbox(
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
		var entry = await dbContext.InboxEntries.SingleOrDefaultAsync(
			candidate =>
				candidate.ConnectedMailboxId == connectedMailboxId && candidate.MessageKey == key,
			cancellationToken
		);

		if (entry is null)
		{
			entry = InboxEntry.Record(
				connectedMailboxId,
				ownerUserId,
				key,
				message.From,
				message.Subject,
				message.ReceivedAt,
				now + options.Value.InboxRetention
			);
			dbContext.InboxEntries.Add(entry);
		}

		entry.Classify(kind, outcome, paymentId, notificationSourceId);
		entry.TryKeepBody(message.Body, now + options.Value.InboxBodyRetention);

		await dbContext.SaveChangesAsync(cancellationToken);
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

	private async Task PurgeAsync(DateTimeOffset now, CancellationToken cancellationToken)
	{
		await dbContext
			.InboxEntries.Where(entry => entry.ExpiresAt <= now)
			.ExecuteDeleteAsync(cancellationToken);

		await dbContext
			.InboxEntries.Where(entry => entry.BodyExpiresAt != null && entry.BodyExpiresAt <= now)
			.ExecuteUpdateAsync(
				setters =>
					setters
						.SetProperty(entry => entry.Body, (string?)null)
						.SetProperty(entry => entry.BodyExpiresAt, (DateTimeOffset?)null),
				cancellationToken
			);
	}

	/// <summary>
	/// Stable across retries of the same message, distinct between messages.
	/// Hashed so the key carries nothing readable from the message itself.
	/// </summary>
	private static string MessageKeyOf(EmailMessage message) =>
		Convert.ToHexString(
			SHA256.HashData(
				Encoding.UTF8.GetBytes(
					$"{message.From}\n{message.Subject}\n{message.ReceivedAt.UtcTicks}\n{message.Body}"
				)
			)
		);
}
