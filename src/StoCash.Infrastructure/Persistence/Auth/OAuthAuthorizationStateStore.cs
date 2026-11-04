using Microsoft.Data.Sqlite;
using StoCash.Domain.Identity;

namespace StoCash.Infrastructure.Persistence.Auth;

/// <summary>
/// Reads and writes in-flight external sign-ins, found by the digest of the
/// state value the provider echoes back.
/// </summary>
public sealed class OAuthAuthorizationStateStore(SqliteConnectionFactory connections)
{
	private const string Columns =
		"Id, Provider, StateHash, CodeVerifier, ReturnUrl, CreatedAt, ExpiresAt, ConsumedAt, "
		+ "Purpose, UserId";

	public async Task<OAuthAuthorizationState?> FindByStateHashAsync(
		string stateHash,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText =
			$"SELECT {Columns} FROM OAuthAuthorizationStates WHERE StateHash = $stateHash;";
		command.Parameters.AddWithValue("$stateHash", stateHash);

		await using var reader = await command.ExecuteReaderAsync(cancellationToken);
		return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
	}

	public async Task AddAsync(
		OAuthAuthorizationState state,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = """
			INSERT INTO OAuthAuthorizationStates
				(Id, Provider, StateHash, CodeVerifier, ReturnUrl, CreatedAt, ExpiresAt,
				 ConsumedAt, Purpose, UserId)
			VALUES
				($id, $provider, $stateHash, $codeVerifier, $returnUrl, $createdAt, $expiresAt,
				 $consumedAt, $purpose, $userId);
			""";

		AddParameters(command, state);
		await command.ExecuteNonQueryAsync(cancellationToken);
	}

	/// <summary>
	/// Spends a single-use row the caller has consumed in memory. Only the
	/// first of two concurrent redemptions changes the row; false tells the
	/// other one it lost and must be refused.
	/// </summary>
	public async Task<bool> ConsumeAsync(
		OAuthAuthorizationState state,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = """
			UPDATE OAuthAuthorizationStates SET ConsumedAt = $consumedAt
			WHERE Id = $id AND ConsumedAt IS NULL;
			""";

		AddParameters(command, state);
		return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
	}

	/// <summary>
	/// Clears attempts that expired without ever coming back. Nothing depends
	/// on them, and an abandoned sign-in is the common case — most of these
	/// rows are never read again.
	/// </summary>
	public async Task<int> DeleteExpiredAsync(
		DateTimeOffset now,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		// `<=`, not `<`: OAuthAuthorizationState.IsRedeemable treats an attempt
		// as dead at ExpiresAt, so the sweep uses the same boundary rather
		// than leaving a row that is already unusable.
		command.CommandText = "DELETE FROM OAuthAuthorizationStates WHERE ExpiresAt <= $now;";
		command.Parameters.AddWithValue("$now", SqliteValues.FromTimestamp(now));

		return await command.ExecuteNonQueryAsync(cancellationToken);
	}

	private static void AddParameters(SqliteCommand command, OAuthAuthorizationState state)
	{
		command.Parameters.AddWithValue("$id", SqliteValues.FromGuid(state.Id));
		command.Parameters.AddWithValue("$provider", (int)state.Provider);
		command.Parameters.AddWithValue("$stateHash", state.StateHash);
		command.Parameters.AddWithValue("$codeVerifier", state.CodeVerifier);
		command.Parameters.AddWithValue(
			"$returnUrl",
			SqliteValues.FromOptionalString(state.ReturnUrl)
		);
		command.Parameters.AddWithValue("$createdAt", SqliteValues.FromTimestamp(state.CreatedAt));
		command.Parameters.AddWithValue("$expiresAt", SqliteValues.FromTimestamp(state.ExpiresAt));
		command.Parameters.AddWithValue(
			"$consumedAt",
			SqliteValues.FromOptionalTimestamp(state.ConsumedAt)
		);
		command.Parameters.AddWithValue("$purpose", (int)state.Purpose);
		command.Parameters.AddWithValue(
			"$userId",
			state.UserId is { } userId ? SqliteValues.FromGuid(userId) : DBNull.Value
		);
	}

	private static OAuthAuthorizationState Map(SqliteDataReader reader) =>
		OAuthAuthorizationState.Rehydrate(
			SqliteValues.GetGuid(reader, 0),
			(AuthProvider)reader.GetInt32(1),
			reader.GetString(2),
			reader.GetString(3),
			SqliteValues.GetOptionalString(reader, 4),
			SqliteValues.GetTimestamp(reader, 5),
			SqliteValues.GetTimestamp(reader, 6),
			SqliteValues.GetOptionalTimestamp(reader, 7),
			(OAuthPurpose)reader.GetInt32(8),
			reader.IsDBNull(9) ? null : SqliteValues.GetGuid(reader, 9)
		);
}
