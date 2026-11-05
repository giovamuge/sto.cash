using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;

namespace StoCash.Email.Tests;

/// <summary>What the owner's sto.cash inbox, and its sources, hold after a message went through.</summary>
internal sealed partial class IngestionPipelineFixture
{
	internal Task<List<InboxEntry>> InboxAsync(Guid mailboxId) =>
		_database
			.Context.InboxEntries.AsNoTracking()
			.Where(entry => entry.ConnectedMailboxId == mailboxId)
			.ToListAsync();

	/// <summary>The one source <see cref="ConnectAsync"/> put on a mailbox.</summary>
	internal Task<NotificationSource> SourceOfAsync(Guid mailboxId) =>
		_database
			.Context.NotificationSources.AsNoTracking()
			.SingleAsync(source => source.ConnectedMailboxId == mailboxId);
}
