using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;

namespace StoCash.Email.Ingestion;

/// <summary>Working through one received batch, message by message.</summary>
public sealed partial class EmailIngestionRunner
{
	/// <summary>
	/// Processes a batch in order and acknowledges what was handled — also when
	/// a message fails or the run is stopped halfway, so the checkpoint moves
	/// past the handled messages and no further.
	///
	/// The change tracker is emptied after each message. The worker's one
	/// context lives for the whole batch, and what a message leaves in it — the
	/// payment, the inbox entry, whatever it read — is of no use to the next
	/// but would be walked by every SaveChanges after it. Anything that must
	/// survive a batch is therefore written by id, never through a tracked
	/// entity (the Gmail acknowledgement, the mailbox checkpoint).
	/// </summary>
	private async Task<int> ProcessAsync(
		ReceivedBatch batch,
		NotificationSourceScope scope,
		CancellationToken cancellationToken
	)
	{
		var handled = 0;
		try
		{
			foreach (var message in batch.Messages)
			{
				await pipeline.ProcessAsync(message, scope, cancellationToken);
				dbContext.ChangeTracker.Clear();
				handled++;
			}
		}
		catch
		{
			await AcknowledgeAfterFailureAsync(batch, handled);
			throw;
		}

		// Not cancellable: one UPDATE, and skipping it would only cost
		// reading the same messages again.
		await batch.AcknowledgeAsync(handled, CancellationToken.None);
		return handled;
	}
}
