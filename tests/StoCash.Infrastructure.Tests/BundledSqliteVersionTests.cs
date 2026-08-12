using Microsoft.Data.Sqlite;

namespace StoCash.Infrastructure.Tests;

/// <summary>
/// Pins the version of SQLite actually compiled into the native bundle, rather
/// than the version of the NuGet package that carries it — the two are numbered
/// independently, so only asking the engine itself is conclusive.
/// </summary>
public class BundledSqliteVersionTests
{
	/// <summary>
	/// CVE-2025-6965: in SQLite before 3.50.2 the number of aggregate terms
	/// could exceed the number of columns available, corrupting memory. Rated
	/// High (CVSS 7.2). It reaches StoCash transitively through EF Core, whose
	/// pinned SQLitePCLRaw predates the fix, so the bundle is overridden
	/// explicitly in StoCash.Infrastructure.csproj.
	///
	/// This test is what keeps that override from being dropped by a future
	/// package bump: remove the pin and it fails.
	/// </summary>
	private static readonly Version FixesCve20256965 = new(3, 50, 2);

	[Fact]
	public void The_bundled_engine_is_at_or_above_the_version_that_fixes_cve_2025_6965()
	{
		var actual = ReadSqliteVersion();

		Assert.True(
			actual >= FixesCve20256965,
			$"Bundled SQLite is {actual}; CVE-2025-6965 is only fixed in "
				+ $"{FixesCve20256965} and later."
		);
	}

	private static Version ReadSqliteVersion()
	{
		using var connection = new SqliteConnection("Data Source=:memory:");
		connection.Open();

		using var command = connection.CreateCommand();
		command.CommandText = "SELECT sqlite_version();";

		return Version.Parse((string)command.ExecuteScalar()!);
	}
}
