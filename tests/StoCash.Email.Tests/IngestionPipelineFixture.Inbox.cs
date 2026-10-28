using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Mailboxes;

namespace StoCash.Email.Tests;

/// <summary>What the owner's sto.cash inbox holds after a message went through.</summary>
internal sealed partial class IngestionPipelineFixture
{
	internal Task<List<InboxEntry>> InboxAsync(Guid mailboxId) =>
		_database
			.Context.InboxEntries.AsNoTracking()
			.Where(entry => entry.ConnectedMailboxId == mailboxId)
			.ToListAsync();
}
