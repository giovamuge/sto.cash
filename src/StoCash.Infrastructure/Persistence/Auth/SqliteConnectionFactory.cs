using Microsoft.Data.Sqlite;

namespace StoCash.Infrastructure.Persistence.Auth;

/// <summary>
/// Opens connections for the parts of the database that are read and written
/// without EF Core.
///
/// Connections are opened per operation rather than held: Microsoft.Data.Sqlite
/// pools them, so this costs a handle from the pool rather than a file open,
/// and it keeps each unit of work on its own snapshot instead of pinning a
/// long-lived reader against the WAL.
/// </summary>
public sealed class SqliteConnectionFactory(string connectionString)
{
	public async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
	{
		var connection = new SqliteConnection(connectionString);

		try
		{
			await connection.OpenAsync(cancellationToken);

			// SQLite ignores foreign keys unless asked, per connection. The
			// auth tables cascade from Users, so without this a deleted
			// account would leave its sessions and keys behind — still valid.
			await using var pragma = connection.CreateCommand();
			pragma.CommandText = "PRAGMA foreign_keys=ON;";
			await pragma.ExecuteNonQueryAsync(cancellationToken);

			return connection;
		}
		catch
		{
			await connection.DisposeAsync();
			throw;
		}
	}
}
