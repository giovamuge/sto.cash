using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace StoCash.TestSupport;

/// <summary>
/// A real SQLite database backed by an in-memory connection, kept open for the
/// lifetime of the instance so schema and data survive across queries.
/// </summary>
public sealed class SqliteTestDatabase : IDisposable
{
	private readonly SqliteConnection _connection;

	private readonly List<StoCashDbContext> _others = [];

	public StoCashDbContext Context { get; }

	private readonly IInterceptor[] _interceptors;

	public SqliteTestDatabase(params IInterceptor[] interceptors)
	{
		_interceptors = interceptors;
		_connection = new SqliteConnection("Data Source=:memory:");
		_connection.Open();

		Context = CreateContext();
		_others.Clear();
		Context.Database.EnsureCreated();
	}

	/// <summary>
	/// Another context on the same database: a second writer, for the cases
	/// where two of them load the same row.
	/// </summary>
	public StoCashDbContext CreateContext()
	{
		var options = new DbContextOptionsBuilder<StoCashDbContext>()
			.UseSqlite(_connection)
			.AddInterceptors(RowVersionInterceptor.Instance)
			.AddInterceptors(_interceptors)
			.Options;

		var context = new StoCashDbContext(options);
		_others.Add(context);
		return context;
	}

	public void Dispose()
	{
		foreach (var context in _others)
		{
			context.Dispose();
		}

		Context.Dispose();
		_connection.Dispose();
	}
}
