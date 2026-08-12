using Microsoft.Data.Sqlite;

namespace StoCash.Infrastructure.Tests;

public class SqlSchemaMigratorTests
{
	/// <summary>
	/// Startup runs this every time, so applying an already-applied step must
	/// be a no-op rather than an error — otherwise the second boot fails.
	/// </summary>
	[Fact]
	public async Task Applying_the_same_migrations_twice_changes_nothing()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();

		await using var connection = await database.Connections.OpenAsync(CancellationToken.None);
		await SqlSchemaMigrator.ApplyAsync(connection, AuthSchema.Migrations);

		Assert.Equal(AuthSchema.Migrations.Count, await CountAppliedAsync(connection));
	}

	[Fact]
	public async Task Records_each_step_it_applies()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		await using var connection = await database.Connections.OpenAsync(CancellationToken.None);

		Assert.Equal(AuthSchema.Migrations.Count, await CountAppliedAsync(connection));
	}

	/// <summary>
	/// A step that fails part-way must leave nothing behind — neither the
	/// half-built schema nor a history row claiming it succeeded.
	/// </summary>
	[Fact]
	public async Task A_failing_step_is_neither_applied_nor_recorded()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		await using var connection = await database.Connections.OpenAsync(CancellationToken.None);

		var broken = new SqlMigration(
			"20260812_9999_Broken",
			"CREATE TABLE WillSurvive (Id TEXT); CREATE TABLE Users (Nope TEXT);"
		);

		await Assert.ThrowsAsync<SqliteException>(() =>
			SqlSchemaMigrator.ApplyAsync(connection, [broken])
		);

		Assert.Equal(AuthSchema.Migrations.Count, await CountAppliedAsync(connection));
		Assert.False(await TableExistsAsync(connection, "WillSurvive"));
	}

	[Fact]
	public async Task Applies_a_new_step_added_after_the_first_run()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		await using var connection = await database.Connections.OpenAsync(CancellationToken.None);

		var added = new SqlMigration("20260812_0002_AddThing", "CREATE TABLE Thing (Id TEXT);");
		await SqlSchemaMigrator.ApplyAsync(connection, [.. AuthSchema.Migrations, added]);

		Assert.Equal(AuthSchema.Migrations.Count + 1, await CountAppliedAsync(connection));
		Assert.True(await TableExistsAsync(connection, "Thing"));
	}

	private static async Task<long> CountAppliedAsync(SqliteConnection connection)
	{
		await using var command = connection.CreateCommand();
		command.CommandText = "SELECT COUNT(*) FROM __SqlMigrationsHistory;";
		return (long)(await command.ExecuteScalarAsync())!;
	}

	private static async Task<bool> TableExistsAsync(SqliteConnection connection, string name)
	{
		await using var command = connection.CreateCommand();
		command.CommandText =
			"SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $name;";
		command.Parameters.AddWithValue("$name", name);
		return (long)(await command.ExecuteScalarAsync())! > 0;
	}
}
