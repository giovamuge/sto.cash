using Microsoft.Extensions.Logging;
using StoCash.Application.Abstractions;
using StoCash.Application.Messaging;
using StoCash.Domain.Mailboxes;

namespace StoCash.Email.Gmail;

// One inbox's turn: a fresh access token, then what is new, within its own clock.
public sealed partial class GmailMailboxReceiver
{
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
