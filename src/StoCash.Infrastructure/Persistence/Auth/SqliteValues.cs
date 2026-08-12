using System.Globalization;
using Microsoft.Data.Sqlite;

namespace StoCash.Infrastructure.Persistence.Auth;

/// <summary>
/// Conversions between .NET values and their stored SQLite representation.
///
/// The formats are pinned here rather than left to the provider's defaults so
/// they cannot drift with a package update: a stored timestamp or id that
/// changes shape between versions is a silent data-corruption bug, and this is
/// the kind of detail an ORM would have hidden.
///
/// Timestamps are written as round-trip UTC ("O"), which sorts lexicographically
/// — so a future cleanup job can compare them in SQL without parsing every row.
/// Ids are written as text, matching how EF Core stores them for the rest of
/// the schema, so one database keeps one convention.
/// </summary>
internal static class SqliteValues
{
	internal static string FromGuid(Guid value) => value.ToString();

	internal static string FromTimestamp(DateTimeOffset value) =>
		value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

	internal static object FromOptionalTimestamp(DateTimeOffset? value) =>
		value is null ? DBNull.Value : FromTimestamp(value.Value);

	internal static object FromOptionalString(string? value) =>
		value is null ? DBNull.Value : value;

	internal static Guid GetGuid(SqliteDataReader reader, int ordinal) =>
		Guid.Parse(reader.GetString(ordinal));

	internal static DateTimeOffset GetTimestamp(SqliteDataReader reader, int ordinal) =>
		DateTimeOffset.Parse(
			reader.GetString(ordinal),
			CultureInfo.InvariantCulture,
			DateTimeStyles.RoundtripKind
		);

	internal static DateTimeOffset? GetOptionalTimestamp(SqliteDataReader reader, int ordinal) =>
		reader.IsDBNull(ordinal) ? null : GetTimestamp(reader, ordinal);

	internal static string? GetOptionalString(SqliteDataReader reader, int ordinal) =>
		reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

	/// <summary>
	/// Mirrors the newline-delimited encoding the EF side already uses for
	/// short string lists, so both halves of the database agree.
	/// </summary>
	internal static string FromStringList(IReadOnlyList<string> values) =>
		string.Join('\n', values);

	internal static IReadOnlyList<string> GetStringList(SqliteDataReader reader, int ordinal)
	{
		var raw = reader.GetString(ordinal);
		return raw.Length == 0 ? [] : raw.Split('\n', StringSplitOptions.RemoveEmptyEntries);
	}
}
