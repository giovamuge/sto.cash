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
///
/// Each inbox is read on its own clock (<see cref="PerMailboxTimeout"/>): a
/// slow or failing one is recorded as such and the others are still read.
/// Its boundary moves only when the batch is acknowledged, past the messages
/// that were processed.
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
	/// <summary>Token refresh, search and fetch of one inbox, together.</summary>
	public static readonly TimeSpan PerMailboxTimeout = TimeSpan.FromSeconds(60);

	public async Task<ReceivedBatch> ReceiveAsync(CancellationToken cancellationToken = default)
	{
		if (!protector.IsConfigured || !google.IsConfigured)
		{
			return ReceivedBatch.Empty;
		}

		var credentials = await dbContext
			.MailboxCredentials.Where(credential =>
				credential.ConsecutiveFailures < MailboxCredential.MaxConsecutiveFailures
			)
			.ToListAsync(cancellationToken);
		if (credentials.Count == 0)
		{
			return ReceivedBatch.Empty;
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

		var read =
			new List<(MailboxCredential Credential, long InternalDate, EmailMessage Message)>();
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

			foreach (
				var (internalDate, message) in await PollAsync(
					mailbox,
					credential,
					query,
					cancellationToken
				)
			)
			{
				read.Add((credential, internalDate, message));
			}
		}

		// Failures, successes and revoked grants are saved now; boundaries
		// only once the messages behind them were processed.
		await dbContext.SaveChangesAsync(cancellationToken);

		return new ReceivedBatch(
			[.. read.Select(entry => entry.Message)],
			async (handled, acknowledgeCancellation) =>
			{
				if (handled == 0)
				{
					return;
				}

				// Each inbox's messages are oldest first, so the handled ones
				// of an inbox are a prefix of its own and its boundary stops
				// at the last of them.
				foreach (var (credential, internalDate, _) in read.Take(handled))
				{
					credential.Advance(internalDate);
				}
				await dbContext.SaveChangesAsync(acknowledgeCancellation);
			}
		);
	}

	private async Task<IReadOnlyList<(long InternalDate, EmailMessage Message)>> PollAsync(
		ConnectedMailbox mailbox,
		MailboxCredential credential,
		string query,
		CancellationToken cancellationToken
	)
	{
		var now = timeProvider.GetUtcNow();
		var refreshToken = protector.Unprotect(credential.ProtectedRefreshToken);
		using var bound = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		bound.CancelAfter(PerMailboxTimeout);

		try
		{
			var token = await google.RefreshAccessTokenAsync(refreshToken, bound.Token);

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

			var messages = await ReadNewAsync(accessToken, mailbox, credential, query, bound.Token);
			credential.RecordSuccess(now);
			return messages;
		}
		// A timeout — this inbox's own, or the HTTP client's — is this inbox
		// failing, not the run being stopped: only the caller's token is that.
		catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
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
