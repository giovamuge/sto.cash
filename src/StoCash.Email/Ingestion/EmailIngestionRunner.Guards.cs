using Microsoft.Extensions.Logging;
using StoCash.Application.Messaging;

namespace StoCash.Email.Ingestion;

/// <summary>The two ways a run protects the mailbox's progress: bounded reads, saved acknowledgements.</summary>
public sealed partial class EmailIngestionRunner
{
	/// <summary>
	/// Saves the progress made before the failure without hiding the failure
	/// itself, which is what the worker's exit code reports.
	/// </summary>
	private async Task AcknowledgeAfterFailureAsync(ReceivedBatch batch, int handled)
	{
		try
		{
			await batch.AcknowledgeAsync(handled, CancellationToken.None);
		}
		catch (Exception ex)
		{
			logger.LogError(
				ex,
				"Could not save the checkpoint after {Handled} handled message(s); they will be read again",
				handled
			);
		}
	}

	/// <summary>
	/// Returns null when the mailbox did not answer in time. The timeout
	/// guards against a stalled IMAP connection holding the process open
	/// indefinitely — with a periodic scheduler that would eventually pile up
	/// runs that never finish.
	/// </summary>
	private async Task<ReceivedBatch?> ReceiveWithTimeoutAsync(
		Func<CancellationToken, Task<ReceivedBatch>> receive,
		TimeSpan cycleTimeout,
		CancellationToken cancellationToken
	)
	{
		using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(
			cancellationToken
		);
		timeoutSource.CancelAfter(cycleTimeout);

		try
		{
			return await receive(timeoutSource.Token);
		}
		catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
		{
			logger.LogError(
				"Mailbox did not respond within {CycleTimeout}; no message was consumed and the "
					+ "next run will resume from the same checkpoint",
				cycleTimeout
			);
			return null;
		}
	}
}
