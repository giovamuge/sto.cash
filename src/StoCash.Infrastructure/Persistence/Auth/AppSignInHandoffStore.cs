using Microsoft.Data.Sqlite;
using StoCash.Domain.Identity;

namespace StoCash.Infrastructure.Persistence.Auth;

/// <summary>Reads and writes app sign-in handoffs, found by digest like every other bearer credential.</summary>
public sealed class AppSignInHandoffStore(SqliteConnectionFactory connections)
{
	private const string Columns =
		"Id, UserId, CodeHash, Challenge, CreatedAt, ExpiresAt, ConsumedAt";

	public async Task<AppSignInHandoff?> FindByCodeHashAsync(
		string codeHash,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText =
			$"SELECT {Columns} FROM AppSignInHandoffs WHERE CodeHash = $codeHash;";
		command.Parameters.AddWithValue("$codeHash", codeHash);

		await using var reader = await command.ExecuteReaderAsync(cancellationToken);
		return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
	}

	public async Task AddAsync(
		AppSignInHandoff handoff,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = """
			INSERT INTO AppSignInHandoffs
				(Id, UserId, CodeHash, Challenge, CreatedAt, ExpiresAt, ConsumedAt)
			VALUES
				($id, $userId, $codeHash, $challenge, $createdAt, $expiresAt, NULL);
			""";
		command.Parameters.AddWithValue("$id", SqliteValues.FromGuid(handoff.Id));
		command.Parameters.AddWithValue("$userId", SqliteValues.FromGuid(handoff.UserId));
		command.Parameters.AddWithValue("$codeHash", handoff.CodeHash);
		command.Parameters.AddWithValue("$challenge", handoff.Challenge);
		command.Parameters.AddWithValue(
			"$createdAt",
			SqliteValues.FromTimestamp(handoff.CreatedAt)
		);
		command.Parameters.AddWithValue(
			"$expiresAt",
			SqliteValues.FromTimestamp(handoff.ExpiresAt)
		);
		await command.ExecuteNonQueryAsync(cancellationToken);
	}

	/// <summary>
	/// Spends a handoff the caller consumed in memory. Only the first of two
	/// concurrent redemptions changes the row; false tells the other it lost.
	/// </summary>
	public async Task<bool> ConsumeAsync(
		AppSignInHandoff handoff,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = """
			UPDATE AppSignInHandoffs SET ConsumedAt = $consumedAt
			WHERE Id = $id AND ConsumedAt IS NULL;
			""";
		command.Parameters.AddWithValue("$id", SqliteValues.FromGuid(handoff.Id));
		command.Parameters.AddWithValue(
			"$consumedAt",
			SqliteValues.FromOptionalTimestamp(handoff.ConsumedAt)
		);

		return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
	}

	public async Task<int> DeleteExpiredAsync(
		DateTimeOffset now,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = "DELETE FROM AppSignInHandoffs WHERE ExpiresAt <= $now;";
		command.Parameters.AddWithValue("$now", SqliteValues.FromTimestamp(now));

		return await command.ExecuteNonQueryAsync(cancellationToken);
	}

	private static AppSignInHandoff Map(SqliteDataReader reader) =>
		AppSignInHandoff.Rehydrate(
			SqliteValues.GetGuid(reader, 0),
			SqliteValues.GetGuid(reader, 1),
			reader.GetString(2),
			reader.GetString(3),
			SqliteValues.GetTimestamp(reader, 4),
			SqliteValues.GetTimestamp(reader, 5),
			SqliteValues.GetOptionalTimestamp(reader, 6)
		);
}
