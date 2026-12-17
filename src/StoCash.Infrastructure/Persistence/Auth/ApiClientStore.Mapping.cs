using Microsoft.Data.Sqlite;
using StoCash.Domain.Identity;

namespace StoCash.Infrastructure.Persistence.Auth;

/// <summary>Columns to a key and back.</summary>
public sealed partial class ApiClientStore
{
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
		command.Parameters.AddWithValue("$isTest", client.IsTest ? 1 : 0);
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
			SqliteValues.GetOptionalTimestamp(reader, 9),
			reader.GetInt64(10) != 0
		);
}
