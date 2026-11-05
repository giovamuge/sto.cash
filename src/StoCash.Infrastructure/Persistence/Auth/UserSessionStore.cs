using Microsoft.Data.Sqlite;
using StoCash.Domain.Identity;

namespace StoCash.Infrastructure.Persistence.Auth;

/// <summary>
/// Reads and writes user sessions. <see cref="FindByTokenHashAsync"/> is the
/// single hottest query in the application — it runs on every authenticated
/// request — and is served by a unique index on the digest.
/// </summary>
public sealed class UserSessionStore(SqliteConnectionFactory connections)
{
	private const string Columns =
		"Id, UserId, TokenHash, CreatedAt, ExpiresAt, AbsoluteExpiresAt, LastSeenAt, RevokedAt";

	public async Task<UserSession?> FindByTokenHashAsync(
		string tokenHash,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = $"SELECT {Columns} FROM UserSessions WHERE TokenHash = $tokenHash;";
		command.Parameters.AddWithValue("$tokenHash", tokenHash);

		await using var reader = await command.ExecuteReaderAsync(cancellationToken);
		return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
	}

	public async Task AddAsync(UserSession session, CancellationToken cancellationToken = default)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = """
			INSERT INTO UserSessions
				(Id, UserId, TokenHash, CreatedAt, ExpiresAt, AbsoluteExpiresAt, LastSeenAt,
				 RevokedAt)
			VALUES
				($id, $userId, $tokenHash, $createdAt, $expiresAt, $absoluteExpiresAt,
				 $lastSeenAt, $revokedAt);
			""";

		AddParameters(command, session);
		await command.ExecuteNonQueryAsync(cancellationToken);
	}

	public async Task UpdateAsync(
		UserSession session,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = """
			UPDATE UserSessions SET
				ExpiresAt = $expiresAt,
				LastSeenAt = $lastSeenAt,
				RevokedAt = $revokedAt
			WHERE Id = $id;
			""";

		AddParameters(command, session);
		await command.ExecuteNonQueryAsync(cancellationToken);
	}

	/// <summary>
	/// Ends every session a user holds, in one statement. This is what a
	/// password change and a "sign out everywhere" both need, and doing it in
	/// the database avoids loading sessions only to write them straight back.
	/// </summary>
	public async Task<int> RevokeAllForUserAsync(
		Guid userId,
		DateTimeOffset now,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = """
			UPDATE UserSessions SET RevokedAt = $revokedAt
			WHERE UserId = $userId AND RevokedAt IS NULL;
			""";
		command.Parameters.AddWithValue("$userId", SqliteValues.FromGuid(userId));
		command.Parameters.AddWithValue("$revokedAt", SqliteValues.FromTimestamp(now));

		return await command.ExecuteNonQueryAsync(cancellationToken);
	}

	/// <summary>
	/// Removes the sessions that are over: dead from their idle deadline on
	/// (<see cref="UserSession.IsActive"/> is <c>now &lt; ExpiresAt</c>, and the
	/// absolute ceiling is never later). A revoked one expires like any other.
	/// </summary>
	public async Task<int> DeleteExpiredAsync(
		DateTimeOffset now,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = "DELETE FROM UserSessions WHERE ExpiresAt <= $now;";
		command.Parameters.AddWithValue("$now", SqliteValues.FromTimestamp(now));

		return await command.ExecuteNonQueryAsync(cancellationToken);
	}

	private static void AddParameters(SqliteCommand command, UserSession session)
	{
		command.Parameters.AddWithValue("$id", SqliteValues.FromGuid(session.Id));
		command.Parameters.AddWithValue("$userId", SqliteValues.FromGuid(session.UserId));
		command.Parameters.AddWithValue("$tokenHash", session.TokenHash);
		command.Parameters.AddWithValue(
			"$createdAt",
			SqliteValues.FromTimestamp(session.CreatedAt)
		);
		command.Parameters.AddWithValue(
			"$expiresAt",
			SqliteValues.FromTimestamp(session.ExpiresAt)
		);
		command.Parameters.AddWithValue(
			"$absoluteExpiresAt",
			SqliteValues.FromTimestamp(session.AbsoluteExpiresAt)
		);
		command.Parameters.AddWithValue(
			"$lastSeenAt",
			SqliteValues.FromTimestamp(session.LastSeenAt)
		);
		command.Parameters.AddWithValue(
			"$revokedAt",
			SqliteValues.FromOptionalTimestamp(session.RevokedAt)
		);
	}

	private static UserSession Map(SqliteDataReader reader) =>
		UserSession.Rehydrate(
			SqliteValues.GetGuid(reader, 0),
			SqliteValues.GetGuid(reader, 1),
			reader.GetString(2),
			SqliteValues.GetTimestamp(reader, 3),
			SqliteValues.GetTimestamp(reader, 4),
			SqliteValues.GetTimestamp(reader, 5),
			SqliteValues.GetTimestamp(reader, 6),
			SqliteValues.GetOptionalTimestamp(reader, 7)
		);
}
