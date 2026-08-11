using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace StoCash.TestSupport;

/// <summary>
/// A real SQLite database backed by an in-memory connection, kept open for the
/// lifetime of the instance so schema and data survive across queries.
/// </summary>
public sealed class SqliteTestDatabase : IDisposable
{
	private readonly SqliteConnection _connection;

	public StoCashDbContext Context { get; }

	public SqliteTestDatabase()
	{
		_connection = new SqliteConnection("Data Source=:memory:");
		_connection.Open();

		var options = new DbContextOptionsBuilder<StoCashDbContext>()
			.UseSqlite(_connection)
			.Options;

		Context = new StoCashDbContext(options);
		Context.Database.EnsureCreated();
	}

	public void Dispose()
	{
		Context.Dispose();
		_connection.Dispose();
	}
}
