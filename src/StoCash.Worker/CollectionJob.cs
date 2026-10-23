using Microsoft.Extensions.Logging;
using StoCash.Application.Collections;

namespace StoCash.Worker;

/// <summary>
/// Runs the collection job once — instalments, reminders, overdue notices,
/// receipts — and turns the result into a process exit code. Started by its
/// own timer, independently of ingestion: a mail server that refuses to send
/// must not stop mail from being read, nor the other way round.
/// </summary>
public sealed class CollectionJob(CollectionRunner runner, ILogger<CollectionJob> logger)
{
	public async Task<WorkerExitCode> RunAsync(CancellationToken cancellationToken = default)
	{
		try
		{
			var outcome = await runner.RunOnceAsync(cancellationToken);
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
				logger.LogWarning("Collection run was cancelled before it finished");
			}
			else
			{
				logger.LogError(ex, "Collection run failed");
			}

			return exitCode;
		}
	}
}
