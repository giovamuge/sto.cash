using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StoCash.Application.Abstractions;
using StoCash.Application.Mailboxes;
using StoCash.Application.Messaging;
using StoCash.Application.Security;
using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;
using StoCash.Email.Imap;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Email.Direct;

/// <summary>
/// Reads the inboxes customers connected directly, one short connection each.
///
/// Read-only in every sense: the folder is opened with FolderAccess.ReadOnly,
/// so nothing is marked seen, moved or deleted. Only mail the server itself
/// matched against the account's banks and keywords is downloaded
/// (<see cref="DirectSearch"/>), and each message enters the pipeline tagged
/// with that mailbox's ingest address, so attribution and reconciliation treat
/// it exactly like forwarded mail. A mailbox is watched from the moment it is
/// connected; its history is never read.
/// </summary>
public sealed partial class DirectMailboxReceiver(
	StoCashDbContext dbContext,
	DirectImapClientFactory clients,
	ImapMessageReader reader,
	MailboxCheckpointStore checkpoints,
	SecretProtector protector,
	IngestAddressFactory addresses,
	TimeProvider timeProvider,
	ILogger<DirectMailboxReceiver> logger
) : IDirectMailboxReceiver
{
	public async Task<IReadOnlyList<EmailMessage>> ReceiveAsync(
		CancellationToken cancellationToken = default
	)
	{
		if (!protector.IsConfigured)
		{
			return [];
		}

		var credentials = await dbContext
			.MailboxCredentials.Where(credential =>
				credential.ConsecutiveFailures < MailboxCredential.MaxConsecutiveFailures
			)
			.ToListAsync(cancellationToken);

		if (credentials.Count == 0)
		{
			return [];
		}

		var ids = credentials.Select(credential => credential.MailboxId).ToList();
		var mailboxes = await dbContext
			.ConnectedMailboxes.Where(mailbox =>
				ids.Contains(mailbox.Id) && mailbox.Method == MailboxMethod.Direct
			)
			.ToDictionaryAsync(mailbox => mailbox.Id, cancellationToken);
		var sources = (
			await dbContext
				.NotificationSources.AsNoTracking()
				.Where(source => ids.Contains(source.ConnectedMailboxId))
				.ToListAsync(cancellationToken)
		).ToLookup(source => source.ConnectedMailboxId);

		var messages = new List<EmailMessage>();
		foreach (var credential in credentials)
		{
			// No bank to look for means nothing worth a login.
			if (
				!mailboxes.TryGetValue(credential.MailboxId, out var mailbox)
				|| DirectSearch.For([.. sources[mailbox.Id]]) is not { } query
			)
			{
				continue;
			}

			messages.AddRange(await PollAsync(mailbox, credential, query, cancellationToken));
		}

		await dbContext.SaveChangesAsync(cancellationToken);
		return messages;
	}

	private async Task<IReadOnlyList<EmailMessage>> PollAsync(
		ConnectedMailbox mailbox,
		MailboxCredential credential,
		SearchQuery query,
		CancellationToken cancellationToken
	)
	{
		var now = timeProvider.GetUtcNow();
		try
		{
			var settings = new DirectMailboxSettings(
				credential.Host,
				credential.Port,
				credential.UseSsl,
				credential.Username,
				protector.Unprotect(credential.ProtectedPassword)
			);

			using var client = await clients.ConnectAsync(settings, cancellationToken);
			var messages = await ReadNewAsync(client, mailbox, query, cancellationToken);
			await client.DisconnectAsync(quit: true, cancellationToken);

			credential.RecordSuccess(now);
			return messages;
		}
		catch (AuthenticationException)
		{
			credential.RecordFailure("authentication failed", authentication: true, now);
			if (!credential.IsActive)
			{
				// Shown to the owner as "reconnect"; polling stops here rather
				// than getting the account locked by its provider.
				mailbox.DisconnectDirect();
				logger.LogWarning(
					"Direct mailbox {MailboxId} paused after repeated login failures",
					mailbox.Id
				);
			}
			return [];
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			credential.RecordFailure("unreachable", authentication: false, now);
			logger.LogWarning(
				ex,
				"Direct mailbox {MailboxId} could not be read this run",
				mailbox.Id
			);
			return [];
		}
	}
}
