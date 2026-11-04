using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Application.Mailboxes;
using StoCash.Domain.Mailboxes;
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
	/// <summary>
	/// Every account's mailboxes, sources and templates, once, read-only: a
	/// cycle changes none of them through this scope, and tracking them would
	/// only make the change tracker as large as the instance.
	/// </summary>
	public async Task<NotificationSourceScope> LoadScopeAsync(
		CancellationToken cancellationToken = default
	)
	{
		var sources = await dbContext
			.NotificationSources.AsNoTracking()
			.ToListAsync(cancellationToken);
		var templates = await dbContext
			.ExtractionTemplates.AsNoTracking()
			.OrderBy(template => template.CreatedAt)
			.ThenBy(template => template.Id)
			.ToListAsync(cancellationToken);

		if (deploymentOptions.Value.Mode == DeploymentMode.SelfHosted)
		{
			return new NotificationSourceScope([], sources, templates, null);
		}

		var mailboxes = await dbContext
			.ConnectedMailboxes.AsNoTracking()
			.ToListAsync(cancellationToken);

		return new NotificationSourceScope(mailboxes, sources, templates, addresses.Domain);
	}

	/// <summary>
	/// The scope for one message whose recipient is already known — a pushed
	/// message rather than a poll cycle. Loads the one mailbox that address
	/// names (an indexed lookup on its local part) and that mailbox's sources,
	/// instead of every row of both tables for a single message.
	///
	/// Forwarding mailboxes only: a directly connected one has an address as an
	/// internal label and nothing should ever be delivered to it.
	///
	/// An address that does not resolve yields an empty scope, which
	/// <see cref="NotificationSourceScope.Attribute"/> then reports as
	/// unattributable — the same answer the full scope would have given.
	/// </summary>
	public async Task<NotificationSourceScope> LoadScopeForAsync(
		string recipient,
		CancellationToken cancellationToken = default
	)
	{
		if (deploymentOptions.Value.Mode == DeploymentMode.SelfHosted)
		{
			return await LoadScopeAsync(cancellationToken);
		}

		var resolution = addresses.Resolve(recipient);
		if (resolution.Status != IngestAddressStatus.Resolved)
		{
			return new NotificationSourceScope([], [], [], addresses.Domain);
		}

		var mailboxes = await dbContext
			.ConnectedMailboxes.AsNoTracking()
			.Where(mailbox =>
				mailbox.IngestLocalPart == resolution.LocalPart
				&& mailbox.Method == MailboxMethod.Forwarding
			)
			.ToListAsync(cancellationToken);

		if (mailboxes.Count == 0)
		{
			return new NotificationSourceScope([], [], [], addresses.Domain);
		}

		var mailboxId = mailboxes[0].Id;
		var sources = await dbContext
			.NotificationSources.AsNoTracking()
			.Where(source => source.ConnectedMailboxId == mailboxId)
			.ToListAsync(cancellationToken);
		var templates = await dbContext
			.ExtractionTemplates.AsNoTracking()
			.Where(template =>
				dbContext.NotificationSources.Any(source =>
					source.Id == template.NotificationSourceId
					&& source.ConnectedMailboxId == mailboxId
				)
			)
			.OrderBy(template => template.CreatedAt)
			.ThenBy(template => template.Id)
			.ToListAsync(cancellationToken);

		return new NotificationSourceScope(mailboxes, sources, templates, addresses.Domain);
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
}
