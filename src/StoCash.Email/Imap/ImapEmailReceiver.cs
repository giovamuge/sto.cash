using MailKit;
using MailKit.Net.Imap;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StoCash.Application.Abstractions;
using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;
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
/// tracks only the highest UID processed so far. A cycle only reads: the
/// checkpoint moves when the runner acknowledges the batch, past the messages
/// it actually processed and no further, so a stop or a fault mid-batch leaves
/// the rest to be read again. Each cycle searches only UIDs above the
/// checkpoint, so cost stays proportional to new mail rather than mailbox
/// history.
///
/// Registered as a singleton (it owns the persistent connection), so each
/// cycle opens its own short-lived DI scope for the scoped DbContext work.
///
/// This file is the cycle and its checkpoint bookkeeping; what is actually
/// pulled off the server is <c>ImapEmailReceiver.Fetch.cs</c>.
/// </summary>
public sealed partial class ImapEmailReceiver(
	IOptions<ImapReceiverOptions> options,
	ImapConnectionManager connectionManager,
	ImapMessageReader messageReader,
	IServiceScopeFactory scopeFactory,
	ILogger<ImapEmailReceiver> logger
) : IMailboxEmailReceiver
{
	public Task<ReceivedBatch> ReceiveNewMessagesAsync(
		CycleScope scope,
		CancellationToken cancellationToken = default
	) =>
		connectionManager.ExecuteAsync(
			(client, token) => ReceiveFromAsync(client, scope, token),
			cancellationToken
		);

	private async Task<ReceivedBatch> ReceiveFromAsync(
		ImapClient client,
		CycleScope cycleScope,
		CancellationToken cancellationToken
	)
	{
		var folder = await OpenFolderAsync(client, cancellationToken);

		using var services = scopeFactory.CreateScope();
		var checkpoints = services.ServiceProvider.GetRequiredService<MailboxCheckpointStore>();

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
			return ReceivedBatch.Empty;
		}

		if (checkpoint.UidValidity != uidValidity)
		{
			await checkpoints.ResetAsync(folder.FullName, uidValidity, tipUid, cancellationToken);
			logger.LogWarning(
				"UidValidity changed for folder {Folder}: checkpoint reset to UID {Uid}",
				folder.FullName,
				tipUid
			);
			return ReceivedBatch.Empty;
		}

		return await FetchNewMessagesAsync(
			folder,
			cycleScope,
			uidValidity,
			checkpoint.LastProcessedUid,
			tipUid,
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
}
