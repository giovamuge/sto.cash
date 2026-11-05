using Microsoft.Extensions.Logging;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Worker;

/// <summary>
/// Copies the database once and exits, started by its own timer. A failed copy
/// fails the unit, so `systemctl --failed` shows a backup that stopped
/// happening instead of the operator discovering it on the day of a restore.
/// </summary>
public sealed class BackupJob(DatabaseBackup backup, ILogger<BackupJob> logger)
{
	public async Task<WorkerExitCode> RunAsync(CancellationToken cancellationToken = default)
	{
		try
		{
			var result = await backup.RunOnceAsync(cancellationToken);
			logger.LogInformation(
				"Database copied to {Path}; {Pruned} older copies removed",
				result.Path,
				result.Pruned
			);
			return WorkerExitCode.Success;
		}
		catch (Exception ex)
		{
			var exitCode = WorkerExitCodeMapper.FromException(
				ex,
				cancellationToken.IsCancellationRequested
			);
			logger.LogError(ex, "Database backup failed");
			return exitCode;
		}
	}
}
