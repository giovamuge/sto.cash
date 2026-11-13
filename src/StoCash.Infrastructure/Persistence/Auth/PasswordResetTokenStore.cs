using Microsoft.Data.Sqlite;
using StoCash.Domain.Identity;

namespace StoCash.Infrastructure.Persistence.Auth;

/// <summary>
/// Reads and writes password reset tokens, found by digest like every other
/// bearer credential.
/// </summary>
public sealed class PasswordResetTokenStore(SqliteConnectionFactory connections)
{
	private const string Columns = "Id, UserId, TokenHash, CreatedAt, ExpiresAt, ConsumedAt";

	public async Task<PasswordResetToken?> FindByTokenHashAsync(
		string tokenHash,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText =
			$"SELECT {Columns} FROM PasswordResetTokens WHERE TokenHash = $tokenHash;";
		command.Parameters.AddWithValue("$tokenHash", tokenHash);

		await using var reader = await command.ExecuteReaderAsync(cancellationToken);
		return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
	}

	public async Task AddAsync(
		PasswordResetToken reset,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = """
			INSERT INTO PasswordResetTokens
				(Id, UserId, TokenHash, CreatedAt, ExpiresAt, ConsumedAt)
			VALUES
				($id, $userId, $tokenHash, $createdAt, $expiresAt, $consumedAt);
			""";

		command.Parameters.AddWithValue("$id", SqliteValues.FromGuid(reset.Id));
		command.Parameters.AddWithValue("$userId", SqliteValues.FromGuid(reset.UserId));
		command.Parameters.AddWithValue("$tokenHash", reset.TokenHash);
		command.Parameters.AddWithValue("$createdAt", SqliteValues.FromTimestamp(reset.CreatedAt));
		command.Parameters.AddWithValue("$expiresAt", SqliteValues.FromTimestamp(reset.ExpiresAt));
		command.Parameters.AddWithValue(
			"$consumedAt",
			SqliteValues.FromOptionalTimestamp(reset.ConsumedAt)
		);
		await command.ExecuteNonQueryAsync(cancellationToken);
	}

	/// <summary>
	/// Spends a single-use row the caller has consumed in memory. Only the
	/// first of two concurrent redemptions changes the row; false tells the
	/// other one it lost and must be refused.
	/// </summary>
	public async Task<bool> ConsumeAsync(
		PasswordResetToken reset,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = """
			UPDATE PasswordResetTokens SET ConsumedAt = $consumedAt
			WHERE Id = $id AND ConsumedAt IS NULL;
			""";
		command.Parameters.AddWithValue("$id", SqliteValues.FromGuid(reset.Id));
		command.Parameters.AddWithValue(
			"$consumedAt",
			SqliteValues.FromOptionalTimestamp(reset.ConsumedAt)
		);

		return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
	}

	/// <summary>
	/// Invalidates any link still outstanding for a user: asking again retires
	/// the previous one, and a password that was just chosen retires them all.
	/// </summary>
	public async Task<int> ConsumeOutstandingForUserAsync(
		Guid userId,
		DateTimeOffset now,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = """
			UPDATE PasswordResetTokens SET ConsumedAt = $consumedAt
			WHERE UserId = $userId AND ConsumedAt IS NULL;
			""";
		command.Parameters.AddWithValue("$userId", SqliteValues.FromGuid(userId));
		command.Parameters.AddWithValue("$consumedAt", SqliteValues.FromTimestamp(now));

		return await command.ExecuteNonQueryAsync(cancellationToken);
	}

	/// <summary>Removes the links that ran out; an expired one and an unknown one read the same.</summary>
	public async Task<int> DeleteExpiredAsync(
		DateTimeOffset now,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = "DELETE FROM PasswordResetTokens WHERE ExpiresAt <= $now;";
		command.Parameters.AddWithValue("$now", SqliteValues.FromTimestamp(now));

		return await command.ExecuteNonQueryAsync(cancellationToken);
	}

	private static PasswordResetToken Map(SqliteDataReader reader) =>
		PasswordResetToken.Rehydrate(
			SqliteValues.GetGuid(reader, 0),
			SqliteValues.GetGuid(reader, 1),
			reader.GetString(2),
			SqliteValues.GetTimestamp(reader, 3),
			SqliteValues.GetTimestamp(reader, 4),
			SqliteValues.GetOptionalTimestamp(reader, 5)
		);
}
