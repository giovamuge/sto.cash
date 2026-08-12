using Microsoft.Data.Sqlite;

namespace StoCash.Infrastructure.Persistence.Auth;

/// <summary>
/// Applies plain-SQL schema steps, tracking which have run in its own history
/// table.
///
/// This exists because the auth schema is deliberately not managed by EF Core:
/// moving off EF eventually means needing migrations that do not depend on it,
/// and building that on five tables now is cheaper than discovering what it
/// requires while porting the whole schema. It sits beside
/// <c>__EFMigrationsHistory</c> rather than replacing it — the two halves of
/// the database migrate independently until the EF half is ported too.
///
/// Each step runs inside a transaction together with the row that records it,
/// so a failure part-way through leaves the step neither applied nor marked as
/// applied. There is no rollback: recovering from a bad migration is a new
/// forward step, which is the only kind that is safe to run against a database
/// that already took the bad one.
/// </summary>
public static class SqlSchemaMigrator
{
	private const string HistoryTable = "__SqlMigrationsHistory";

	public static async Task ApplyAsync(
		SqliteConnection connection,
		IReadOnlyList<SqlMigration> migrations,
		CancellationToken cancellationToken = default
	)
	{
		await EnsureHistoryTableAsync(connection, cancellationToken);
		var applied = await LoadAppliedIdsAsync(connection, cancellationToken);

		foreach (var migration in migrations)
		{
			if (applied.Contains(migration.Id))
			{
				continue;
			}

			await ApplyOneAsync(connection, migration, cancellationToken);
		}
	}

	private static async Task EnsureHistoryTableAsync(
		SqliteConnection connection,
		CancellationToken cancellationToken
	)
	{
		await using var command = connection.CreateCommand();
		command.CommandText = $"""
			CREATE TABLE IF NOT EXISTS {HistoryTable} (
				Id TEXT NOT NULL PRIMARY KEY,
				AppliedAt TEXT NOT NULL
			);
			""";

		await command.ExecuteNonQueryAsync(cancellationToken);
	}

	private static async Task<HashSet<string>> LoadAppliedIdsAsync(
		SqliteConnection connection,
		CancellationToken cancellationToken
	)
	{
		await using var command = connection.CreateCommand();
		command.CommandText = $"SELECT Id FROM {HistoryTable};";

		var applied = new HashSet<string>(StringComparer.Ordinal);
		await using var reader = await command.ExecuteReaderAsync(cancellationToken);
		while (await reader.ReadAsync(cancellationToken))
		{
			applied.Add(reader.GetString(0));
		}

		return applied;
	}

	private static async Task ApplyOneAsync(
		SqliteConnection connection,
		SqlMigration migration,
		CancellationToken cancellationToken
	)
	{
		await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

		await using (var command = connection.CreateCommand())
		{
			command.Transaction = (SqliteTransaction)transaction;
			command.CommandText = migration.Sql;
			await command.ExecuteNonQueryAsync(cancellationToken);
		}

		await using (var record = connection.CreateCommand())
		{
			record.Transaction = (SqliteTransaction)transaction;
			record.CommandText =
				$"INSERT INTO {HistoryTable} (Id, AppliedAt) VALUES ($id, $appliedAt);";
			record.Parameters.AddWithValue("$id", migration.Id);
			record.Parameters.AddWithValue(
				"$appliedAt",
				SqliteValues.FromTimestamp(DateTimeOffset.UtcNow)
			);
			await record.ExecuteNonQueryAsync(cancellationToken);
		}

		await transaction.CommitAsync(cancellationToken);
	}
}
