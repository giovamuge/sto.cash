using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Application.Mailboxes;
using StoCash.Domain.Notifications;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.NotificationSources;

/// <summary>
/// Resolves which <see cref="NotificationSource"/> an incoming message came
/// from, and loads its extraction templates.
///
/// Two steps, in this order and never the other way round: the address the
/// message was delivered to says whose it is, and only then does the sender
/// pattern pick which of that account's own sources it is. The <c>From</c>
/// header is a check, never an identifier.
///
/// Shared by both ingestion paths (the background poller and the development
/// simulation endpoint) so the two can never drift on how a message is
/// attributed. Callers processing a batch load the scope once via
/// <see cref="LoadScopeAsync"/>, so a poll cycle does not re-query per message.
/// </summary>
public sealed class NotificationSourceResolver(
	StoCashDbContext dbContext,
	IngestAddressFactory addresses,
	IOptions<DeploymentOptions> deploymentOptions
)
{
	public async Task<NotificationSourceScope> LoadScopeAsync(
		CancellationToken cancellationToken = default
	)
	{
		var sources = await dbContext.NotificationSources.ToListAsync(cancellationToken);

		if (deploymentOptions.Value.Mode == DeploymentMode.SelfHosted)
		{
			return new NotificationSourceScope([], sources, null);
		}

		var mailboxes = await dbContext.ConnectedMailboxes.ToListAsync(cancellationToken);

		return new NotificationSourceScope(mailboxes, sources, addresses.Domain);
	}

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
}
