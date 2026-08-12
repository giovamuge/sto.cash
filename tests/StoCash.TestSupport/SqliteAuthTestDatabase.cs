using Microsoft.Data.Sqlite;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.TestSupport;

/// <summary>
/// A real SQLite database for the stores that reach it through
/// <see cref="SqliteConnectionFactory"/>.
///
/// It cannot use a plain <c>:memory:</c> source the way
/// <see cref="SqliteTestDatabase"/> does: that gives every connection its own
/// private database, and these stores open a fresh connection per operation,
/// so a row written by one would be invisible to the next. A uniquely named
/// shared-cache database is shared across connections instead, and the anchor
/// connection below keeps it alive — the moment the last connection closes,
/// SQLite discards it.
/// </summary>
public sealed class SqliteAuthTestDatabase : IAsyncDisposable
{
	private readonly SqliteConnection _anchor;

	public SqliteConnectionFactory Connections { get; }

	private SqliteAuthTestDatabase(SqliteConnection anchor, SqliteConnectionFactory connections)
	{
		_anchor = anchor;
		Connections = connections;
	}

	public static async Task<SqliteAuthTestDatabase> CreateAsync()
	{
		var connectionString = $"Data Source=file:auth-{Guid.NewGuid():N}?mode=memory&cache=shared";

		var anchor = new SqliteConnection(connectionString);
		await anchor.OpenAsync();

		var connections = new SqliteConnectionFactory(connectionString);
		await using (var connection = await connections.OpenAsync(CancellationToken.None))
		{
			await SqlSchemaMigrator.ApplyAsync(connection, AuthSchema.Migrations);
		}

		return new SqliteAuthTestDatabase(anchor, connections);
	}

	public async ValueTask DisposeAsync() => await _anchor.DisposeAsync();
}
