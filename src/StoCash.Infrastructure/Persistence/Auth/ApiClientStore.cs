using Microsoft.Data.Sqlite;
using StoCash.Domain.Identity;

namespace StoCash.Infrastructure.Persistence.Auth;

/// <summary>
/// Reads and writes API keys. Like a session, a key is found by the digest of
/// the presented secret and never by the secret itself.
/// </summary>
public sealed class ApiClientStore(SqliteConnectionFactory connections)
{
	private const string Columns =
		"Id, OwnerUserId, Name, KeyPreview, SecretHash, Scopes, CreatedAt, ExpiresAt, "
		+ "LastUsedAt, RevokedAt";

	public async Task<ApiClient?> FindBySecretHashAsync(
		string secretHash,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = $"SELECT {Columns} FROM ApiClients WHERE SecretHash = $secretHash;";
		command.Parameters.AddWithValue("$secretHash", secretHash);

		await using var reader = await command.ExecuteReaderAsync(cancellationToken);
		return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
	}

	public async Task<IReadOnlyList<ApiClient>> ListByOwnerAsync(
		Guid ownerUserId,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText =
			$"SELECT {Columns} FROM ApiClients WHERE OwnerUserId = $ownerUserId "
			+ "ORDER BY CreatedAt DESC;";
		command.Parameters.AddWithValue("$ownerUserId", SqliteValues.FromGuid(ownerUserId));

		var clients = new List<ApiClient>();
		await using var reader = await command.ExecuteReaderAsync(cancellationToken);
		while (await reader.ReadAsync(cancellationToken))
		{
			clients.Add(Map(reader));
		}

		return clients;
	}

	public async Task AddAsync(ApiClient client, CancellationToken cancellationToken = default)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = """
			INSERT INTO ApiClients
				(Id, OwnerUserId, Name, KeyPreview, SecretHash, Scopes, CreatedAt, ExpiresAt,
				 LastUsedAt, RevokedAt)
			VALUES
				($id, $ownerUserId, $name, $keyPreview, $secretHash, $scopes, $createdAt,
				 $expiresAt, $lastUsedAt, $revokedAt);
			""";

		AddParameters(command, client);
		await command.ExecuteNonQueryAsync(cancellationToken);
	}

	public async Task UpdateAsync(ApiClient client, CancellationToken cancellationToken = default)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = """
			UPDATE ApiClients SET
				Name = $name,
				Scopes = $scopes,
				ExpiresAt = $expiresAt,
				LastUsedAt = $lastUsedAt,
				RevokedAt = $revokedAt
			WHERE Id = $id;
			""";

		AddParameters(command, client);
		await command.ExecuteNonQueryAsync(cancellationToken);
	}

	/// <summary>
	/// Ends every key an account holds, in one statement: what a password
	/// reset needs, since whoever had the old password could have minted one.
	/// </summary>
	public async Task<int> RevokeAllForOwnerAsync(
		Guid ownerUserId,
		DateTimeOffset now,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = """
			UPDATE ApiClients SET RevokedAt = $revokedAt
			WHERE OwnerUserId = $ownerUserId AND RevokedAt IS NULL;
			""";
		command.Parameters.AddWithValue("$ownerUserId", SqliteValues.FromGuid(ownerUserId));
		command.Parameters.AddWithValue("$revokedAt", SqliteValues.FromTimestamp(now));

		return await command.ExecuteNonQueryAsync(cancellationToken);
	}

	private static void AddParameters(SqliteCommand command, ApiClient client)
	{
		command.Parameters.AddWithValue("$id", SqliteValues.FromGuid(client.Id));
		command.Parameters.AddWithValue("$ownerUserId", SqliteValues.FromGuid(client.OwnerUserId));
		command.Parameters.AddWithValue("$name", client.Name);
		command.Parameters.AddWithValue("$keyPreview", client.KeyPreview);
		command.Parameters.AddWithValue("$secretHash", client.SecretHash);
		command.Parameters.AddWithValue("$scopes", SqliteValues.FromStringList(client.Scopes));
		command.Parameters.AddWithValue("$createdAt", SqliteValues.FromTimestamp(client.CreatedAt));
		command.Parameters.AddWithValue(
			"$expiresAt",
			SqliteValues.FromOptionalTimestamp(client.ExpiresAt)
		);
		command.Parameters.AddWithValue(
			"$lastUsedAt",
			SqliteValues.FromOptionalTimestamp(client.LastUsedAt)
		);
		command.Parameters.AddWithValue(
			"$revokedAt",
			SqliteValues.FromOptionalTimestamp(client.RevokedAt)
		);
	}

	private static ApiClient Map(SqliteDataReader reader) =>
		ApiClient.Rehydrate(
			SqliteValues.GetGuid(reader, 0),
			SqliteValues.GetGuid(reader, 1),
			reader.GetString(2),
			reader.GetString(3),
			reader.GetString(4),
			SqliteValues.GetStringList(reader, 5),
			SqliteValues.GetTimestamp(reader, 6),
			SqliteValues.GetOptionalTimestamp(reader, 7),
			SqliteValues.GetOptionalTimestamp(reader, 8),
			SqliteValues.GetOptionalTimestamp(reader, 9)
		);
}
