using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace StoCash.Infrastructure.Tests;

public sealed class DatabaseBackupTests : IDisposable
{
	private static readonly DateTimeOffset Now = new(2026, 10, 28, 3, 15, 0, TimeSpan.Zero);

	private readonly string _directory = Path.Combine(
		Path.GetTempPath(),
		"stocash-backup-tests",
		Guid.NewGuid().ToString("N")
	);

	[Fact]
	public async Task The_copy_is_a_readable_database_with_the_same_rows()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		await new UserStore(database.Connections).AddAsync(
			User.Register("anna@example.com", "Anna", "v1.210000.c2FsdA==.aGFzaA==", Now)
		);

		var result = await Backup(database, Now).RunOnceAsync(CancellationToken.None);

		Assert.Equal(Path.Combine(_directory, "stocash-20261028T031500Z.db"), result.Path);
		await using var copy = new SqliteConnection($"Data Source={result.Path};Mode=ReadOnly");
		await copy.OpenAsync();
		await using var count = copy.CreateCommand();
		count.CommandText = "SELECT COUNT(*) FROM Users;";
		Assert.Equal(1L, await count.ExecuteScalarAsync());
	}

	[Fact]
	public async Task Only_the_newest_copies_are_kept_and_no_partial_file_is_left()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();

		for (var day = 0; day < 4; day++)
		{
			await Backup(database, Now.AddDays(day), keep: 2).RunOnceAsync(CancellationToken.None);
		}

		string[] left =
		[
			.. Directory.GetFiles(_directory).Select(path => Path.GetFileName(path)).Order(),
		];
		Assert.Equal(["stocash-20261030T031500Z.db", "stocash-20261031T031500Z.db"], left);
	}

	[Fact]
	public async Task Files_the_backup_did_not_write_are_never_pruned()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		Directory.CreateDirectory(_directory);
		var unrelated = Path.Combine(_directory, "notes.txt");
		await File.WriteAllTextAsync(unrelated, "keep me");

		await Backup(database, Now, keep: 1).RunOnceAsync(CancellationToken.None);
		await Backup(database, Now.AddDays(1), keep: 1).RunOnceAsync(CancellationToken.None);

		Assert.True(File.Exists(unrelated));
	}

	public void Dispose()
	{
		if (Directory.Exists(_directory))
		{
			Directory.Delete(_directory, recursive: true);
		}
	}

	private DatabaseBackup Backup(
		SqliteAuthTestDatabase database,
		DateTimeOffset at,
		int keep = 14
	) =>
		new(
			database.Connections,
			Options.Create(new DatabaseBackupOptions { Directory = _directory, Keep = keep }),
			new FakeTimeProvider(at)
		);
}
