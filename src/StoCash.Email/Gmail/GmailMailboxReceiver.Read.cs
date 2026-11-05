using Microsoft.Extensions.Logging;
using MimeKit;
using StoCash.Application.Messaging;
using StoCash.Domain.Mailboxes;
using StoCash.Email.Parsing;

namespace StoCash.Email.Gmail;

/// <summary>One inbox: matches newer than the boundary, in the order Google received them.</summary>
public sealed partial class GmailMailboxReceiver
{
	/// <summary>
	/// All or nothing per run: if any match cannot be fetched nothing is
	/// returned, so the boundary stays put and the whole batch is asked for
	/// again next run — a message is never skipped. Reconciliation is
	/// idempotent, so what was already handled costs nothing the second time.
	/// Returned oldest first, each with the receive time its acknowledgement
	/// moves the boundary to.
	/// </summary>
	private async Task<IReadOnlyList<(long InternalDate, EmailMessage Message)>> ReadNewAsync(
		string accessToken,
		ConnectedMailbox mailbox,
		MailboxCredential credential,
		string query,
		CancellationToken cancellationToken
	)
	{
		var ids = await gmail.SearchAsync(accessToken, query, cancellationToken);
		if (ids.Count == 0)
		{
			return [];
		}

		var fetched = new List<(long InternalDate, byte[] Raw)>(ids.Count);
		foreach (var id in ids)
		{
			if (await gmail.GetRawAsync(accessToken, id, cancellationToken) is not { } message)
			{
				logger.LogWarning(
					"Gmail mailbox {MailboxId}: a match could not be fetched",
					mailbox.Id
				);
				return [];
			}

			// after: is second-granular; the boundary is to the millisecond.
			if (message.InternalDate > credential.WatchFrom)
			{
				fetched.Add((message.InternalDate, message.Raw));
			}
		}

		var label = addresses.IsConfigured ? addresses.AddressFor(mailbox) : null;
		var messages = new List<(long, EmailMessage)>(fetched.Count);
		foreach (var (internalDate, raw) in fetched.OrderBy(entry => entry.InternalDate))
		{
			using var stream = new MemoryStream(raw, writable: false);
			// Persistent: read in place from the buffer, which lives to the
			// end of this iteration.
			var mime = await MimeMessage.LoadAsync(stream, persistent: true, cancellationToken);
			var (message, unreadable) = await MimeEmail.ReadAsync(mime, label, cancellationToken);
			if (unreadable > 0)
			{
				logger.LogWarning(
					"Could not extract text from {Count} PDF attachment(s) in mailbox {MailboxId}",
					unreadable,
					mailbox.Id
				);
			}

			messages.Add((internalDate, message));
		}

		return messages;
	}
}
