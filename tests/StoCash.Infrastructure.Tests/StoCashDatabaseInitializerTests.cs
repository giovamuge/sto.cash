using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace StoCash.Infrastructure.Tests;

/// <summary>
/// Startup migration runs before the host's own lifetime exists, so the only
/// thing that can end it early is the token the entry point passes in. These
/// pin that the token is honoured, and that stopping leaves nothing behind.
/// </summary>
public class StoCashDatabaseInitializerTests
{
	[Fact]
	public async Task A_stop_requested_before_it_starts_migrates_nothing()
	{
		await using var database = await StartupDatabase.OpenAsync();
		using var stop = new CancellationTokenSource();
		await stop.CancelAsync();

		await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
			StoCashDatabaseInitializer.InitializeAsync(
				database.Context,
				database.Connections,
				stop.Token
			)
		);

		Assert.Equal(0, await database.TableCountAsync());
	}

	/// <summary>Without this the test above could pass against an empty schema by accident.</summary>
	[Fact]
	public async Task Without_a_stop_it_creates_the_schema()
	{
		await using var database = await StartupDatabase.OpenAsync();

		await StoCashDatabaseInitializer.InitializeAsync(
			database.Context,
			database.Connections,
			CancellationToken.None
		);

		Assert.True(await database.TableCountAsync() > 0);
	}

	/// <summary>
	/// A shared-cache in-memory database, so the EF context and the raw
	/// connection factory the initializer also uses see the same file.
	/// </summary>
	private sealed class StartupDatabase : IAsyncDisposable
	{
		private readonly SqliteConnection _anchor;

		private StartupDatabase(
			SqliteConnection anchor,
			StoCashDbContext context,
			SqliteConnectionFactory connections
		)
		{
			_anchor = anchor;
			Context = context;
			Connections = connections;
		}

		public StoCashDbContext Context { get; }

		public SqliteConnectionFactory Connections { get; }

		public static async Task<StartupDatabase> OpenAsync()
		{
			var connectionString =
				$"Data Source=file:startup-{Guid.NewGuid():N}?mode=memory&cache=shared";

			var anchor = new SqliteConnection(connectionString);
			await anchor.OpenAsync();

			var options = new DbContextOptionsBuilder<StoCashDbContext>()
				.UseSqlite(connectionString)
				.Options;

			return new StartupDatabase(
				anchor,
				new StoCashDbContext(options),
				new SqliteConnectionFactory(connectionString)
			);
		}

		public async Task<long> TableCountAsync()
		{
			await using var command = _anchor.CreateCommand();
			command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table';";
			return (long)(await command.ExecuteScalarAsync())!;
		}

		public async ValueTask DisposeAsync()
		{
			await Context.DisposeAsync();
			await _anchor.DisposeAsync();
		}
	}
}
