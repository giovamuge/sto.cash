using MailKit;
using MailKit.Search;
using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;

namespace StoCash.Email.Imap;

/// <summary>
/// What one cycle actually pulls off the server, and what it declines to.
///
/// Two narrowing passes before any body is downloaded. The server is asked
/// only for new UIDs whose sender could matter (<see cref="ServerSearch"/>),
/// and of those only the cheap envelope — plus the two recipient headers — is
/// fetched to decide whether the message is worth reading in full. A message
/// on no live ingest address belongs to nobody and is skipped unread.
///
/// The checkpoint moves to the tip the folder had when it was opened, not to
/// the last message returned: what the server filtered out is past too. It
/// stops short of a message whose download failed, so that one is retried.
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
		uint tipUid,
		CancellationToken cancellationToken
	)
	{
		// The tip was read when the folder was opened; bounding the range by
		// it means mail arriving mid-cycle is left whole for the next one.
		if (tipUid <= lastProcessedUid)
		{
			return [];
		}

		var scope = await scopeLoader.LoadScopeAsync(cancellationToken);
		var range = new UniqueIdRange(uidValidity, lastProcessedUid + 1, tipUid);

		SearchQuery query = SearchQuery.Uids(range);
		if (ServerSearch.ForSenders(scope.AllSources) is { } senders)
		{
			query = query.And(senders);
		}

		var candidateUids = await folder.SearchAsync(query, cancellationToken);
		var messages = new List<EmailMessage>(candidateUids.Count);
		var advanceTo = tipUid;

		if (candidateUids.Count > 0)
		{
			var request = new FetchRequest(
				MessageSummaryItems.Envelope | MessageSummaryItems.UniqueId
			)
			{
				Headers = new HeaderSet(RecipientHeaders),
			};

			var summaries = await folder.FetchAsync(candidateUids, request, cancellationToken);

			foreach (var summary in summaries.OrderBy(item => item.UniqueId.Id))
			{
				if (!ImapMessageReader.IsRelevant(summary, scope))
				{
					continue;
				}

				var message = await messageReader.ReadAsync(
					folder,
					summary.UniqueId,
					cancellationToken
				);
				if (message is null)
				{
					// Stop the checkpoint before it; later messages are still
					// returned, and reconciliation is idempotent if they are
					// read again next time.
					advanceTo = Math.Min(advanceTo, summary.UniqueId.Id - 1);
					continue;
				}

				messages.Add(message);
			}
		}

		if (advanceTo > lastProcessedUid)
		{
			await checkpoints.AdvanceAsync(folder.FullName, advanceTo, cancellationToken);
		}

		return messages;
	}
}
