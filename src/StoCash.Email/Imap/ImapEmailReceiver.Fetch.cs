using MailKit;
using MailKit.Search;
using Microsoft.Extensions.Logging;
using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;

namespace StoCash.Email.Imap;

/// <summary>
/// What one cycle actually pulls off the server, and what it declines to.
///
/// Only UIDs above the checkpoint are searched, and of those only the cheap
/// envelope — plus the two recipient headers — is fetched before deciding
/// whether the message is worth downloading in full. A message on no live
/// ingest address belongs to nobody, so it is skipped without its body ever
/// being read, and the checkpoint advances past it either way.
/// </summary>
public sealed partial class ImapEmailReceiver
{
	/// <summary>
	/// Asked for alongside the envelope so relevance can be scoped to the
	/// mailbox the message was actually delivered to. See
	/// <see cref="ImapMessageReader.ResolveRecipient(IMessageSummary)"/> for
	/// why both, and in this order.
	/// </summary>
	private static readonly string[] RecipientHeaders = ["Delivered-To", "X-Original-To"];

	private async Task<IReadOnlyList<EmailMessage>> FetchNewMessagesAsync(
		IMailFolder folder,
		NotificationSourceResolver scopeLoader,
		MailboxCheckpointStore checkpoints,
		uint uidValidity,
		uint lastProcessedUid,
		CancellationToken cancellationToken
	)
	{
		var range = new UniqueIdRange(uidValidity, lastProcessedUid + 1, UniqueId.MaxValue.Id);
		var candidateUids = await folder.SearchAsync(SearchQuery.Uids(range), cancellationToken);
		if (candidateUids.Count == 0)
		{
			return [];
		}

		var scope = await scopeLoader.LoadScopeAsync(cancellationToken);

		// The recipient headers come down with the envelope, so the cheap pass
		// can already tell whose message this is and skip one addressed to
		// nobody without downloading it.
		var request = new FetchRequest(MessageSummaryItems.Envelope | MessageSummaryItems.UniqueId)
		{
			Headers = new HeaderSet(RecipientHeaders),
		};

		var summaries = await folder.FetchAsync(candidateUids, request, cancellationToken);

		var messages = new List<EmailMessage>(summaries.Count);

		foreach (var summary in summaries.OrderBy(item => item.UniqueId.Id))
		{
			var uid = summary.UniqueId;

			if (ImapMessageReader.IsRelevant(summary, scope))
			{
				var message = await messageReader.ReadAsync(folder, uid, cancellationToken);
				if (message is null)
				{
					continue;
				}

				messages.Add(message);
			}

			await checkpoints.AdvanceAsync(folder.FullName, uid.Id, cancellationToken);
		}

		return messages;
	}
}
