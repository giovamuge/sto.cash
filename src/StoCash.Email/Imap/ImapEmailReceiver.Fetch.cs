using MailKit;
using MailKit.Search;
using Microsoft.Extensions.DependencyInjection;
using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;
using StoCash.Infrastructure.Persistence;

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
/// Once acknowledged, the checkpoint moves to the tip the folder had when it
/// was opened, not to the last message returned: what the server filtered out
/// is past too. It stops short of a message whose download failed, so that one
/// is retried, and short of the first message the runner did not get to.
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

	private async Task<ReceivedBatch> FetchNewMessagesAsync(
		IMailFolder folder,
		CycleScope cycleScope,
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
			return ReceivedBatch.Empty;
		}

		var scope = await cycleScope.GetAsync(cancellationToken);
		var range = new UniqueIdRange(uidValidity, lastProcessedUid + 1, tipUid);

		SearchQuery query = SearchQuery.Uids(range);
		if (ServerSearch.ForSenders(scope.AllSources) is { } senders)
		{
			query = query.And(senders);
		}

		var candidateUids = await folder.SearchAsync(query, cancellationToken);
		var read = new List<(uint Uid, EmailMessage Message)>(candidateUids.Count);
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

				read.Add((summary.UniqueId.Id, message));
			}
		}

		return Batch(folder.FullName, lastProcessedUid, advanceTo, read);
	}

	/// <summary>
	/// Everything read, and the checkpoint it earns once processed: the whole
	/// range when every message was handled, otherwise up to just before the
	/// first one that was not. Saved in a scope of its own — the cycle's is
	/// gone by the time the runner has processed the batch.
	/// </summary>
	private ReceivedBatch Batch(
		string folder,
		uint lastProcessedUid,
		uint advanceTo,
		List<(uint Uid, EmailMessage Message)> read
	) =>
		new(
			[.. read.Select(entry => entry.Message)],
			async (handled, cancellationToken) =>
			{
				var target =
					handled == read.Count ? advanceTo : Math.Min(advanceTo, read[handled].Uid - 1);
				if (target <= lastProcessedUid)
				{
					return;
				}

				using var services = scopeFactory.CreateScope();
				await services
					.ServiceProvider.GetRequiredService<MailboxCheckpointStore>()
					.AdvanceAsync(folder, target, cancellationToken);
			}
		);
}
