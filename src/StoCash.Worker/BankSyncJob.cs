using Microsoft.Extensions.Logging;
using StoCash.Application.Banking;

namespace StoCash.Worker;

/// <summary>
/// Reads every connected bank account that is due once, settling what the
/// credits prove, and turns the result into an exit code. Its own timer: a
/// bank that does not answer must not stop mail from being read.
/// </summary>
public sealed class BankSyncJob(BankSyncRunner runner, ILogger<BankSyncJob> logger)
{
	public async Task<WorkerExitCode> RunAsync(CancellationToken cancellationToken = default)
	{
		try
		{
			return WorkerExitCodeMapper.FromOutcome(await runner.RunOnceAsync(cancellationToken));
		}
		catch (Exception ex)
		{
			var exitCode = WorkerExitCodeMapper.FromException(
				ex,
				cancellationToken.IsCancellationRequested
			);
			if (exitCode == WorkerExitCode.Cancelled)
			{
				logger.LogWarning("Bank sync was cancelled before it finished");
			}
			else
			{
				logger.LogError(ex, "Bank sync failed");
			}

			return exitCode;
		}
	}
}
