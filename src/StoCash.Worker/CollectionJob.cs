using Microsoft.Extensions.Logging;
using StoCash.Application.Collections;
using StoCash.Application.Housekeeping;

namespace StoCash.Worker;

/// <summary>
/// Runs the collection job once — instalments, reminders, overdue notices,
/// receipts — then the housekeeping that shares its hourly timer (requests
/// nobody paid in time marked Expired, expired sessions and links removed),
/// and turns the result into a process exit code. Started by its own timer,
/// independently of ingestion: a mail server that refuses to send must not
/// stop mail from being read, nor the other way round.
/// </summary>
public sealed class CollectionJob(
	CollectionRunner runner,
	HousekeepingRunner housekeeping,
	ILogger<CollectionJob> logger
)
{
	public async Task<WorkerExitCode> RunAsync(CancellationToken cancellationToken = default)
	{
		try
		{
			var outcome = await runner.RunOnceAsync(cancellationToken);
			await housekeeping.RunOnceAsync(cancellationToken);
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
