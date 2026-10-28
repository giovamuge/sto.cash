using System.Globalization;
using Microsoft.Extensions.Options;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Infrastructure.Persistence;

/// <summary>
/// Copies the whole database to a timestamped file and keeps the newest few.
///
/// <c>VACUUM INTO</c> writes a consistent snapshot from a read transaction, so
/// it is safe in WAL mode while the API keeps writing — unlike copying the
/// file, which can catch the database and its -wal out of step. The copy is
/// written under a temporary name and renamed only once complete, so a run
/// killed halfway never leaves something that looks like a backup.
/// </summary>
public sealed class DatabaseBackup(
	SqliteConnectionFactory connections,
	IOptions<DatabaseBackupOptions> options,
	TimeProvider time
)
{
	private const string Prefix = "stocash-";
	private const string Extension = ".db";

	public async Task<DatabaseBackupResult> RunOnceAsync(CancellationToken cancellationToken)
	{
		var settings = options.Value;
		Directory.CreateDirectory(settings.Directory);

		var stamp = time.GetUtcNow().ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
		var path = Path.Combine(settings.Directory, Prefix + stamp + Extension);
		var partial = path + ".partial";

		await using (var connection = await connections.OpenAsync(cancellationToken))
		{
			await using var command = connection.CreateCommand();
			command.CommandText = "VACUUM INTO $path;";
			command.Parameters.AddWithValue("$path", partial);
			await command.ExecuteNonQueryAsync(cancellationToken);
		}

		File.Move(partial, path, overwrite: true);

		return new DatabaseBackupResult(path, Prune(settings.Directory, settings.Keep));
	}

	/// <summary>
	/// The names sort chronologically, so the oldest are simply the last ones
	/// after a descending sort. Only files this class wrote are considered.
	/// </summary>
	private static int Prune(string directory, int keep)
	{
		var stale = Directory
			.EnumerateFiles(directory, Prefix + "*" + Extension)
			.OrderDescending(StringComparer.Ordinal)
			.Skip(Math.Max(keep, 1))
			.ToList();

		foreach (var file in stale)
		{
			File.Delete(file);
		}

		return stale.Count;
	}
}

public sealed record DatabaseBackupResult(string Path, int Pruned);

public sealed class DatabaseBackupOptions
{
	public const string SectionName = "Backup";

	/// <summary>A directory on another volume than /data, or the copy dies with it.</summary>
	public string Directory { get; set; } = "/backups";

	/// <summary>How many copies to keep; at least one always survives.</summary>
	public int Keep { get; set; } = 14;
}
