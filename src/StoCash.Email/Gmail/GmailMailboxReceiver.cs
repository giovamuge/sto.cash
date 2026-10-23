using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StoCash.Application.Abstractions;
using StoCash.Application.Mailboxes;
using StoCash.Application.Messaging;
using StoCash.Application.Security;
using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Email.Gmail;

/// <summary>
/// Reads the Gmail inboxes customers connected directly, through the Gmail API
/// with the read-only grant they gave on Google's consent screen.
///
/// Only mail Google itself matched against the account's banks and keywords is
/// downloaded (<see cref="GmailQuery"/>), and only mail received after the
/// grant: an inbox's history is never read. Each message enters the pipeline
/// tagged with its mailbox's ingest address — here only a label for "this
/// account", since whose it is was settled by the consent — so attribution and
/// reconciliation treat it exactly like forwarded mail.
///
/// This is not the operational mailbox, which ImapEmailReceiver reads with
/// StoCash's own credentials; that path is untouched by this one.
/// </summary>
public sealed partial class GmailMailboxReceiver(
	StoCashDbContext dbContext,
	GmailApiClient gmail,
	IGmailAuthorization google,
	SecretProtector protector,
	IngestAddressFactory addresses,
	TimeProvider timeProvider,
	ILogger<GmailMailboxReceiver> logger
) : IDirectMailboxReceiver
{
	public async Task<IReadOnlyList<EmailMessage>> ReceiveAsync(
		CancellationToken cancellationToken = default
	)
	{
		if (!protector.IsConfigured || !google.IsConfigured)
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
			// No bank to look for means nothing worth a token.
			if (
				!mailboxes.TryGetValue(credential.MailboxId, out var mailbox)
				|| GmailQuery.For([.. sources[mailbox.Id]], credential.WatchFrom) is not { } query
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
		string query,
		CancellationToken cancellationToken
	)
	{
		var now = timeProvider.GetUtcNow();
		var token = await google.RefreshAccessTokenAsync(
			protector.Unprotect(credential.ProtectedRefreshToken),
			cancellationToken
		);

		if (token.Status == GmailAccessTokenStatus.Revoked)
		{
			// Definitive: the owner withdrew access (or Google expired it).
			// Shown as "reconnect"; nothing is retried against a dead grant.
			credential.RecordFailure("access revoked", authentication: true, now);
			mailbox.DisconnectDirect();
			logger.LogWarning("Gmail access for mailbox {MailboxId} was revoked", mailbox.Id);
			return [];
		}

		if (token.Value is not { } accessToken)
		{
			credential.RecordFailure("google unavailable", authentication: false, now);
			return [];
		}

		try
		{
			var messages = await ReadNewAsync(
				accessToken,
				mailbox,
				credential,
				query,
				cancellationToken
			);
			credential.RecordSuccess(now);
			return messages;
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			credential.RecordFailure("unreachable", authentication: false, now);
			logger.LogWarning(
				ex,
				"Gmail mailbox {MailboxId} could not be read this run",
				mailbox.Id
			);
			return [];
		}
	}
}
