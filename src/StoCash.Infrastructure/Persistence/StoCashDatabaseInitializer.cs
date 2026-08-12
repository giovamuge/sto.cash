using Microsoft.EntityFrameworkCore;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Infrastructure.Persistence;

/// <summary>
/// Brings the database up to date and puts it in the journal mode StoCash
/// needs. Owned by the API host: it is the only component that may change the
/// schema, so a worker run can never race a migration.
///
/// WAL matters here because the database is opened by more than one process:
/// the resident API container and the short-lived worker container both map
/// the same file. In the default rollback-journal mode a writer blocks
/// readers, so an ingestion run and an HTTP request would contend for the
/// whole file. Under WAL readers and a writer proceed concurrently, which is
/// exactly the access pattern of "API serving requests while the worker
/// reconciles". The setting is persistent — it is stored in the database file
/// itself, so the worker inherits it without setting anything.
/// </summary>
public static class StoCashDatabaseInitializer
{
	public static async Task InitializeAsync(
		StoCashDbContext dbContext,
		SqliteConnectionFactory connections,
		CancellationToken cancellationToken = default
	)
	{
		await dbContext.Database.MigrateAsync(cancellationToken);

		// WAL is only meaningful for a real file; an in-memory test database
		// neither needs it nor accepts it.
		if (dbContext.Database.IsSqlite())
		{
			await dbContext.Database.ExecuteSqlRawAsync(
				"PRAGMA journal_mode=WAL;",
				cancellationToken
			);
		}

		// The identity tables are not part of the EF model, so they migrate
		// on their own. This runs second, once EF has created the file.
		await using var connection = await connections.OpenAsync(cancellationToken);
		await SqlSchemaMigrator.ApplyAsync(connection, AuthSchema.Migrations, cancellationToken);
	}
}
