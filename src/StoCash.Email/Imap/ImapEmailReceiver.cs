using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StoCash.Application.Abstractions;
using StoCash.Application.Messaging;
using StoCash.Email.Configuration;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Email.Imap;

/// <summary>
/// Generic IMAP receiver for the mailbox StoCash operates. Provider-agnostic:
/// works with Gmail (app password) or any other IMAP server via plain
/// configuration, using the IMAP protocol directly (no vendor API). This is
/// the one operational mailbox for every connected account, regardless of
/// whether an account's notifications arrive via the user's forwarding filter
/// or directly — either way it is just IMAP mail to poll.
///
/// Messages are never marked \Seen: a single MailboxCheckpoint row per folder
/// tracks only the highest UID processed so far. A UID advances the checkpoint
/// only after its message has been handled, so a failed cycle naturally
/// retries. Each cycle searches only UIDs above the checkpoint, so cost stays
/// proportional to new mail rather than mailbox history.
///
/// Registered as a singleton (it owns the persistent connection), so each
/// cycle opens its own short-lived DI scope for the scoped DbContext work.
/// </summary>
public sealed class ImapEmailReceiver(
	IOptions<ImapReceiverOptions> options,
	ImapConnectionManager connectionManager,
	ImapMessageReader messageReader,
	IServiceScopeFactory scopeFactory,
	ILogger<ImapEmailReceiver> logger
) : IMailboxEmailReceiver
{
	public Task<IReadOnlyList<EmailMessage>> ReceiveNewMessagesAsync(
		CancellationToken cancellationToken = default
	) => connectionManager.ExecuteAsync(ReceiveFromAsync, cancellationToken);

	private async Task<IReadOnlyList<EmailMessage>> ReceiveFromAsync(
		ImapClient client,
		CancellationToken cancellationToken
	)
	{
		var folder = await OpenFolderAsync(client, cancellationToken);

		using var scope = scopeFactory.CreateScope();
		var dbContext = scope.ServiceProvider.GetRequiredService<StoCashDbContext>();
		var checkpoints = scope.ServiceProvider.GetRequiredService<MailboxCheckpointStore>();

		var uidValidity = folder.UidValidity;
		var tipUid = folder.UidNext.HasValue ? folder.UidNext.Value.Id - 1 : 0;

		var checkpoint = await checkpoints.FindAsync(folder.FullName, cancellationToken);

		if (checkpoint is null)
		{
			await checkpoints.CreateAsync(folder.FullName, uidValidity, tipUid, cancellationToken);
			logger.LogInformation(
				"First time watching folder {Folder}: checkpoint bootstrapped at UID {Uid}, "
					+ "not backfilling existing mail",
				folder.FullName,
				tipUid
			);
			return [];
		}

		if (checkpoint.UidValidity != uidValidity)
		{
			await checkpoints.ResetAsync(folder.FullName, uidValidity, tipUid, cancellationToken);
			logger.LogWarning(
				"UidValidity changed for folder {Folder}: checkpoint reset to UID {Uid}",
				folder.FullName,
				tipUid
			);
			return [];
		}

		return await FetchNewMessagesAsync(
			folder,
			dbContext,
			checkpoints,
			uidValidity,
			checkpoint.LastProcessedUid,
			cancellationToken
		);
	}

	private async Task<IMailFolder> OpenFolderAsync(
		ImapClient client,
		CancellationToken cancellationToken
	)
	{
		var configured = options.Value.Folder;
		var folder = configured.Equals("INBOX", StringComparison.OrdinalIgnoreCase)
			? client.Inbox
			: await client.GetFolderAsync(configured, cancellationToken);

		await folder.OpenAsync(FolderAccess.ReadWrite, cancellationToken);
		return folder;
	}

	private async Task<IReadOnlyList<EmailMessage>> FetchNewMessagesAsync(
		IMailFolder folder,
		StoCashDbContext dbContext,
		MailboxCheckpointStore checkpoints,
		uint uidValidity,
		uint lastProcessedUid,
		CancellationToken cancellationToken
	)
	{
		var range = new UniqueIdRange(uidValidity, lastProcessedUid + 1, UniqueId.MaxValue.Id);
		var candidateUids = await folder.SearchAsync(SearchQuery.Uids(range), cancellationToken);
		if (candidateUids.Count == 0)
		{
			return [];
		}

		var sources = await dbContext.NotificationSources.ToListAsync(cancellationToken);
		var request = new FetchRequest(MessageSummaryItems.Envelope | MessageSummaryItems.UniqueId);
		var summaries = await folder.FetchAsync(candidateUids, request, cancellationToken);

		var messages = new List<EmailMessage>(summaries.Count);

		foreach (var summary in summaries.OrderBy(item => item.UniqueId.Id))
		{
			var uid = summary.UniqueId;

			if (ImapMessageReader.IsRelevant(summary.Envelope, sources))
			{
				var message = await messageReader.ReadAsync(folder, uid, cancellationToken);
				if (message is null)
				{
					continue;
				}

				messages.Add(message);
			}

			await checkpoints.AdvanceAsync(folder.FullName, uid.Id, cancellationToken);
		}

		return messages;
	}
}
