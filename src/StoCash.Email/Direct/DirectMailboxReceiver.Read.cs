using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using StoCash.Application.Messaging;
using StoCash.Domain.Mailboxes;

namespace StoCash.Email.Direct;

/// <summary>One inbox: new UIDs only, matched on the server, read without a trace.</summary>
public sealed partial class DirectMailboxReceiver
{
	private async Task<IReadOnlyList<EmailMessage>> ReadNewAsync(
		ImapClient client,
		ConnectedMailbox mailbox,
		SearchQuery query,
		CancellationToken cancellationToken
	)
	{
		var inbox = client.Inbox;
		await inbox.OpenAsync(FolderAccess.ReadOnly, cancellationToken);

		// Its own checkpoint, apart from the operational mailbox's folders.
		var key = $"direct:{mailbox.Id:N}";
		var tip = inbox.UidNext is { } next ? next.Id - 1 : 0;
		var checkpoint = await checkpoints.FindAsync(key, cancellationToken);

		if (checkpoint is null || checkpoint.UidValidity != inbox.UidValidity)
		{
			// Watch from now: an inbox's history is not ours to read.
			if (checkpoint is null)
			{
				await checkpoints.CreateAsync(key, inbox.UidValidity, tip, cancellationToken);
			}
			else
			{
				await checkpoints.ResetAsync(key, inbox.UidValidity, tip, cancellationToken);
			}
			return [];
		}

		var last = checkpoint.LastProcessedUid;
		if (tip <= last)
		{
			return [];
		}

		var range = new UniqueIdRange(inbox.UidValidity, last + 1, tip);
		var matches = await inbox.SearchAsync(
			SearchQuery.Uids(range).And(query),
			cancellationToken
		);
		var deliveredTo = addresses.IsConfigured ? addresses.AddressFor(mailbox) : null;

		var messages = new List<EmailMessage>(matches.Count);
		var advanceTo = tip;
		foreach (var uid in matches.OrderBy(match => match.Id))
		{
			var message = await reader.ReadAsync(inbox, uid, cancellationToken);
			if (message is null)
			{
				advanceTo = Math.Min(advanceTo, uid.Id - 1);
				continue;
			}

			// The inbox is the owner's: whose message this is was settled by
			// the login, and the ingest address is how the pipeline says so.
			messages.Add(message with { DeliveredTo = deliveredTo });
		}

		if (advanceTo > last)
		{
			await checkpoints.AdvanceAsync(key, advanceTo, cancellationToken);
		}

		return messages;
	}
}
