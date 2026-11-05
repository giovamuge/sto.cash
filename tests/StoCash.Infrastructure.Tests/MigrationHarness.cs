using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace StoCash.Infrastructure.Tests;

/// <summary>
/// A real migration run on an in-memory database: take the schema to one
/// migration, put rows in with raw SQL exactly as the code of that time wrote
/// them, move to another migration, and look at what is there.
/// </summary>
internal sealed class MigrationHarness : IDisposable
{
	private readonly SqliteConnection _connection = new("Data Source=:memory:");

	public StoCashDbContext Context { get; }

	public MigrationHarness()
	{
		_connection.Open();
		Context = new StoCashDbContext(
			new DbContextOptionsBuilder<StoCashDbContext>().UseSqlite(_connection).Options
		);
	}

	public string Migration(string suffix) =>
		Context
			.Database.GetMigrations()
			.Single(id => id.EndsWith(suffix, StringComparison.Ordinal));

	/// <summary>The migration applied just before the one named by <paramref name="suffix"/>.</summary>
	public string Before(string suffix)
	{
		var all = Context.Database.GetMigrations().ToList();
		return all[all.IndexOf(Migration(suffix)) - 1];
	}

	public void MigrateTo(string migrationId)
	{
		// A migration turns enforcement back on when it finishes; the rows
		// inserted here point at parents that do not exist.
		Execute("PRAGMA foreign_keys = 0");
		Context.GetService<IMigrator>().Migrate(migrationId);
	}

	/// <summary>
	/// Every migration after the one under test too: the context reads with the
	/// current model, which expects the current schema.
	/// </summary>
	public void MigrateToLatest()
	{
		Execute("PRAGMA foreign_keys = 0");
		Context.GetService<IMigrator>().Migrate();
	}

	/// <summary>
	/// Inserts one row. Columns not given get a value that satisfies NOT NULL
	/// (unique per call, so unique indexes do not collide) and NULL otherwise.
	/// </summary>
	public void Insert(string table, IReadOnlyDictionary<string, object?> values)
	{
		Execute("PRAGMA foreign_keys = 0");

		var columns = Query(
			$"PRAGMA table_info(\"{table}\")",
			row => (Name: row.GetString(1), Type: row.GetString(2), NotNull: row.GetInt64(3) == 1)
		);

		var provided = columns
			.Select(column =>
				(
					column.Name,
					Value: values.TryGetValue(column.Name, out var given) ? given
					: column.NotNull ? Filler(column.Type)
					: null
				)
			)
			.ToList();

		using var command = _connection.CreateCommand();
		command.CommandText =
			$"INSERT INTO \"{table}\" ({string.Join(", ", provided.Select(c => $"\"{c.Name}\""))}) "
			+ $"VALUES ({string.Join(", ", provided.Select((_, i) => $"$p{i}"))})";
		for (var i = 0; i < provided.Count; i++)
		{
			command.Parameters.AddWithValue($"$p{i}", provided[i].Value ?? DBNull.Value);
		}

		command.ExecuteNonQuery();
	}

	public void Execute(string sql)
	{
		using var command = _connection.CreateCommand();
		command.CommandText = sql;
		command.ExecuteNonQuery();
	}

	public List<T> Query<T>(string sql, Func<SqliteDataReader, T> read)
	{
		using var command = _connection.CreateCommand();
		command.CommandText = sql;
		using var reader = command.ExecuteReader();
		var rows = new List<T>();
		while (reader.Read())
		{
			rows.Add(read(reader));
		}

		return rows;
	}

	private static object Filler(string declaredType) =>
		declaredType switch
		{
			"INTEGER" => 0L,
			"BLOB" => Array.Empty<byte>(),
			_ => Guid.NewGuid().ToString(),
		};

	public void Dispose()
	{
		Context.Dispose();
		_connection.Dispose();
	}
}
