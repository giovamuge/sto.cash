using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using StoCash.Application.Messaging;

namespace StoCash.Application.Mailboxes;

/// <summary>What keeps the inbox to its retention, and how a message is recognised again.</summary>
public sealed partial class MailboxInbox
{
	/// <summary>
	/// Deletes what has outlived its retention and wipes the bodies that have
	/// outlived theirs. Reading an inbox hides expired entries and bodies
	/// regardless, so this is about not keeping them, not about not showing them.
	/// </summary>
	public async Task PurgeExpiredAsync(CancellationToken cancellationToken = default)
	{
		var now = timeProvider.GetUtcNow();
		await dbContext
			.InboxEntries.Where(entry => entry.ExpiresAt <= now)
			.ExecuteDeleteAsync(cancellationToken);

		await dbContext
			.InboxEntries.Where(entry => entry.BodyExpiresAt != null && entry.BodyExpiresAt <= now)
			.ExecuteUpdateAsync(
				setters =>
					setters
						.SetProperty(entry => entry.Body, (string?)null)
						.SetProperty(entry => entry.BodyExpiresAt, (DateTimeOffset?)null),
				cancellationToken
			);
	}

	/// <summary>
	/// Stable across retries of the same message, distinct between messages.
	/// Hashed so the key carries nothing readable from the message itself.
	/// </summary>
	private static string MessageKeyOf(EmailMessage message) =>
		Convert.ToHexString(
			SHA256.HashData(
				Encoding.UTF8.GetBytes(
					$"{message.From}\n{message.Subject}\n{message.ReceivedAt.UtcTicks}\n{message.Body}"
				)
			)
		);
}
