using Microsoft.Extensions.Logging;
using StoCash.Email.Ingestion;

namespace StoCash.Worker;

/// <summary>
/// Runs the ingestion job once and turns the result into a process exit code.
///
/// Nothing is retried here. The schedule already provides retry: a failed run
/// leaves the mailbox checkpoint untouched, so the next timer tick reprocesses
/// exactly the messages this run did not. Retrying in-process would only widen
/// the window in which two attempts overlap.
/// </summary>
public sealed class IngestionJob(EmailIngestionRunner runner, ILogger<IngestionJob> logger)
{
	public async Task<WorkerExitCode> RunAsync(CancellationToken cancellationToken = default)
	{
		try
		{
			var outcome = await runner.RunOnceAsync(cancellationToken);

			logger.LogInformation(
				"Ingestion run finished: {Status}, {Processed}/{Received} message(s) processed",
				outcome.Status,
				outcome.MessagesProcessed,
				outcome.MessagesReceived
			);

			return WorkerExitCodeMapper.FromOutcome(outcome);
		}
		catch (Exception ex)
		{
			var exitCode = WorkerExitCodeMapper.FromException(
				ex,
				cancellationToken.IsCancellationRequested
			);

			if (exitCode == WorkerExitCode.Cancelled)
			{
				logger.LogWarning("Ingestion run was cancelled before it finished");
			}
			else
			{
				logger.LogError(ex, "Ingestion run failed");
			}

			return exitCode;
		}
	}
}
