using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using StoCash.Application.Messaging;

namespace StoCash.Application.Mailboxes;

/// <summary>What keeps the inbox to its retention, and how a message is recognised again.</summary>
public sealed partial class MailboxInbox
{
	private async Task PurgeAsync(DateTimeOffset now, CancellationToken cancellationToken)
	{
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
