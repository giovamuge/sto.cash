using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Mailboxes;

/// <summary>
/// Whether mail is still coming in, for one owner.
///
/// In Cloud the ingestion mailbox is shared by every customer, so its
/// checkpoint says how another tenant's mail is doing; the owner is told only
/// about their own mailboxes — the last message that reached one of them, or
/// the last time a directly connected Gmail was read. In SelfHosted the
/// operator owns the ingestion mailbox, so its checkpoint is the owner's.
///
/// Dates are ordered by the database, not aggregated: SQLite/EF Core cannot
/// translate an aggregate over a DateTimeOffset column.
/// </summary>
public sealed class IngestionStatusService(
	StoCashDbContext dbContext,
	IOptions<DeploymentOptions> deployment
)
{
	public async Task<DateTimeOffset?> LastIngestedAtAsync(
		Guid ownerUserId,
		CancellationToken cancellationToken = default
	)
	{
		if (deployment.Value.Mode == DeploymentMode.SelfHosted)
		{
			return await dbContext
				.MailboxCheckpoints.AsNoTracking()
				.OrderByDescending(checkpoint => checkpoint.UpdatedAt)
				.Select(checkpoint => (DateTimeOffset?)checkpoint.UpdatedAt)
				.FirstOrDefaultAsync(cancellationToken);
		}

		var lastMessage = await dbContext
			.InboxEntries.AsNoTracking()
			.Where(entry => entry.OwnerUserId == ownerUserId)
			.OrderByDescending(entry => entry.ReceivedAt)
			.Select(entry => (DateTimeOffset?)entry.ReceivedAt)
			.FirstOrDefaultAsync(cancellationToken);

		var lastPoll = await dbContext
			.MailboxCredentials.AsNoTracking()
			.Where(credential =>
				dbContext.ConnectedMailboxes.Any(mailbox =>
					mailbox.Id == credential.MailboxId && mailbox.OwnerUserId == ownerUserId
				)
			)
			.OrderByDescending(credential => credential.LastPolledAt)
			.Select(credential => credential.LastPolledAt)
			.FirstOrDefaultAsync(cancellationToken);

		return lastMessage is { } message && lastPoll is { } poll
			? (message > poll ? message : poll)
			: lastMessage ?? lastPoll;
	}
}
