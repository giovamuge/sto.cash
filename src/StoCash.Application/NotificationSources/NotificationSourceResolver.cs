using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Notifications;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.NotificationSources;

/// <summary>
/// Resolves which <see cref="NotificationSource"/> an incoming message came
/// from, by the same sender rule used to build that source's mailbox filter,
/// and loads its extraction templates.
///
/// Shared by both ingestion paths (the background poller and the development
/// simulation endpoint) so the two can never drift on how a message is
/// attributed to a source.
///
/// Callers processing a batch load the source list once via
/// <see cref="LoadSourcesAsync"/> and pass it to <see cref="Match"/> per
/// message, so a poll cycle does not re-query per message.
/// </summary>
public sealed class NotificationSourceResolver(StoCashDbContext dbContext)
{
	public async Task<IReadOnlyList<NotificationSource>> LoadSourcesAsync(
		CancellationToken cancellationToken = default
	) => await dbContext.NotificationSources.ToListAsync(cancellationToken);

	public static NotificationSource? Match(
		IReadOnlyList<NotificationSource> sources,
		string fromAddress
	)
	{
		for (var index = 0; index < sources.Count; index++)
		{
			if (sources[index].MatchesSender(fromAddress))
			{
				return sources[index];
			}
		}

		return null;
	}

	/// <summary>
	/// Loads the templates configured for a matched source, oldest first.
	/// Ordering is applied client-side: SQLite/EF Core cannot translate
	/// ORDER BY on a DateTimeOffset column.
	/// </summary>
	public async Task<NotificationSourceMatch> WithTemplatesAsync(
		NotificationSource? source,
		CancellationToken cancellationToken = default
	)
	{
		if (source is null)
		{
			return NotificationSourceMatch.None;
		}

		var templates = await dbContext
			.ExtractionTemplates.Where(template => template.NotificationSourceId == source.Id)
			.ToListAsync(cancellationToken);

		templates.Sort(static (left, right) => left.CreatedAt.CompareTo(right.CreatedAt));

		return new NotificationSourceMatch(source, templates);
	}

	/// <summary>One-shot resolution for callers handling a single message.</summary>
	public async Task<NotificationSourceMatch> ResolveAsync(
		string fromAddress,
		CancellationToken cancellationToken = default
	)
	{
		var sources = await LoadSourcesAsync(cancellationToken);
		return await WithTemplatesAsync(Match(sources, fromAddress), cancellationToken);
	}
}
