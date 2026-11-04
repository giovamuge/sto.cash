using Microsoft.EntityFrameworkCore;
using StoCash.Application.Messaging;
using StoCash.Domain.Mailboxes;

namespace StoCash.Email.Gmail;

/// <summary>Moving each inbox's boundary once the mail behind it was processed.</summary>
public sealed partial class GmailMailboxReceiver
{
	/// <summary>
	/// Each inbox's messages are oldest first, so the handled ones of an inbox
	/// are a prefix of its own and its boundary stops at the last of them.
	/// Moved by the credential's id, forward only: the worker clears its change
	/// tracker between messages, and a change to a credential it no longer
	/// tracks would save nothing.
	/// </summary>
	private async Task AcknowledgeAsync(
		IReadOnlyList<(MailboxCredential Credential, long InternalDate, EmailMessage Message)> read,
		int handled,
		CancellationToken cancellationToken
	)
	{
		foreach (
			var boundary in read.Take(handled)
				.GroupBy(entry => entry.Credential.MailboxId)
				.Select(inbox =>
					(MailboxId: inbox.Key, Last: inbox.Max(entry => entry.InternalDate))
				)
		)
		{
			var (mailboxId, internalDate) = boundary;
			await dbContext
				.MailboxCredentials.Where(credential =>
					credential.MailboxId == mailboxId && credential.WatchFrom < internalDate
				)
				.ExecuteUpdateAsync(
					set => set.SetProperty(credential => credential.WatchFrom, internalDate),
					cancellationToken
				);
		}
	}
}
