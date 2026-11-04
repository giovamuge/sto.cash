using Microsoft.Data.Sqlite;
using StoCash.Domain.Identity;

namespace StoCash.Infrastructure.Persistence.Auth;

/// <summary>
/// Reads and writes email verification tokens, found by digest like every
/// other bearer credential.
/// </summary>
public sealed class EmailVerificationTokenStore(SqliteConnectionFactory connections)
{
	private const string Columns = "Id, UserId, TokenHash, Email, CreatedAt, ExpiresAt, ConsumedAt";

	public async Task<EmailVerificationToken?> FindByTokenHashAsync(
		string tokenHash,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText =
			$"SELECT {Columns} FROM EmailVerificationTokens WHERE TokenHash = $tokenHash;";
		command.Parameters.AddWithValue("$tokenHash", tokenHash);

		await using var reader = await command.ExecuteReaderAsync(cancellationToken);
		return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
	}

	public async Task AddAsync(
		EmailVerificationToken verification,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = """
			INSERT INTO EmailVerificationTokens
				(Id, UserId, TokenHash, Email, CreatedAt, ExpiresAt, ConsumedAt)
			VALUES
				($id, $userId, $tokenHash, $email, $createdAt, $expiresAt, $consumedAt);
			""";

		AddParameters(command, verification);
		await command.ExecuteNonQueryAsync(cancellationToken);
	}

	/// <summary>
	/// Removes the links that ran out. One that never came back is the common
	/// case, and an unknown link and an expired one are answered the same
	/// (<c>InvalidOrExpired</c>), so nothing is lost by forgetting it.
	/// </summary>
	public async Task<int> DeleteExpiredAsync(
		DateTimeOffset now,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = "DELETE FROM EmailVerificationTokens WHERE ExpiresAt <= $now;";
		command.Parameters.AddWithValue("$now", SqliteValues.FromTimestamp(now));

		return await command.ExecuteNonQueryAsync(cancellationToken);
	}

	/// <summary>
	/// Spends a single-use row the caller has consumed in memory. Only the
	/// first of two concurrent redemptions changes the row; false tells the
	/// other one it lost and must be refused.
	/// </summary>
	public async Task<bool> ConsumeAsync(
		EmailVerificationToken verification,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = """
			UPDATE EmailVerificationTokens SET ConsumedAt = $consumedAt
			WHERE Id = $id AND ConsumedAt IS NULL;
			""";

		AddParameters(command, verification);
		return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
	}

	/// <summary>
	/// Invalidates any link still outstanding for a user, so issuing a fresh
	/// one retires the previous. Without this, every resend would leave
	/// another working link in another inbox copy.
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
			UPDATE EmailVerificationTokens SET ConsumedAt = $consumedAt
			WHERE UserId = $userId AND ConsumedAt IS NULL;
			""";
		command.Parameters.AddWithValue("$userId", SqliteValues.FromGuid(userId));
		command.Parameters.AddWithValue("$consumedAt", SqliteValues.FromTimestamp(now));

		return await command.ExecuteNonQueryAsync(cancellationToken);
	}

	private static void AddParameters(SqliteCommand command, EmailVerificationToken verification)
	{
		command.Parameters.AddWithValue("$id", SqliteValues.FromGuid(verification.Id));
		command.Parameters.AddWithValue("$userId", SqliteValues.FromGuid(verification.UserId));
		command.Parameters.AddWithValue("$tokenHash", verification.TokenHash);
		command.Parameters.AddWithValue("$email", verification.Email);
		command.Parameters.AddWithValue(
			"$createdAt",
			SqliteValues.FromTimestamp(verification.CreatedAt)
		);
		command.Parameters.AddWithValue(
			"$expiresAt",
			SqliteValues.FromTimestamp(verification.ExpiresAt)
		);
		command.Parameters.AddWithValue(
			"$consumedAt",
			SqliteValues.FromOptionalTimestamp(verification.ConsumedAt)
		);
	}

	private static EmailVerificationToken Map(SqliteDataReader reader) =>
		EmailVerificationToken.Rehydrate(
			SqliteValues.GetGuid(reader, 0),
			SqliteValues.GetGuid(reader, 1),
			reader.GetString(2),
			reader.GetString(3),
			SqliteValues.GetTimestamp(reader, 4),
			SqliteValues.GetTimestamp(reader, 5),
			SqliteValues.GetOptionalTimestamp(reader, 6)
		);
}
