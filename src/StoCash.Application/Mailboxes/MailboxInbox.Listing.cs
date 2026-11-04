using Microsoft.EntityFrameworkCore;
using StoCash.Application.Paging;
using StoCash.Domain.Mailboxes;

namespace StoCash.Application.Mailboxes;

/// <summary>Reading the inbox, a page at a time.</summary>
public sealed partial class MailboxInbox
{
	/// <summary>
	/// The unexpired entries of one of the owner's mailboxes, newest first.
	/// Asked for no particular page, the newest <see cref="PageSize"/>: an
	/// inbox is something to glance at, and a client that wants further back
	/// follows the cursor.
	/// </summary>
	public Task<Page<InboxEntry>> ListAsync(
		Guid ownerUserId,
		Guid connectedMailboxId,
		PageRequest page = default,
		CancellationToken cancellationToken = default
	)
	{
		var now = timeProvider.GetUtcNow();
		if (!page.IsPaged)
		{
			page = new PageRequest(PageSize, null, null);
		}

		var query = dbContext
			.InboxEntries.AsNoTracking()
			.Where(entry =>
				entry.OwnerUserId == ownerUserId
				&& entry.ConnectedMailboxId == connectedMailboxId
				&& entry.ExpiresAt > now
			);

		if (page.After is { } cursor)
		{
			var at = cursor.Instant;
			var after = cursor.Id;
			query = query.Where(entry =>
				entry.ReceivedAt < at || (entry.ReceivedAt == at && entry.Id.CompareTo(after) < 0)
			);
		}

		return query
			.OrderByDescending(entry => entry.ReceivedAt)
			.ThenByDescending(entry => entry.Id)
			.ToPageAsync(
				page,
				entry => PageCursor.At(entry.ReceivedAt, entry.Id),
				cancellationToken
			);
	}
}
