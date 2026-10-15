using Microsoft.Data.Sqlite;
using StoCash.Domain.Identity;

namespace StoCash.Infrastructure.Persistence.Auth;

/// <summary>
/// Reads and writes user accounts with plain ADO.NET.
///
/// Every query here is a literal string and every column is read by ordinal,
/// so there is nothing for a trimmer to lose and nothing resolved at runtime.
/// The cost is that adding a column means touching the mapper — which is the
/// honest trade for a data path that a Native AOT build can follow end to end.
/// </summary>
public sealed partial class UserStore(SqliteConnectionFactory connections)
{
	private const string Columns =
		"Id, Email, DisplayName, PasswordHash, CreatedAt, RegisteredAt, EmailVerifiedAt, "
		+ "DefaultCallbackUrl, WebhookSecret, WebhookSecretIssuedAt";

	public Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
		FindSingleAsync(
			$"SELECT {Columns} FROM Users WHERE Id = $id;",
			("$id", SqliteValues.FromGuid(id)),
			cancellationToken
		);

	/// <summary>
	/// Addresses are stored already normalized, so the lookup normalizes the
	/// input the same way rather than relying on the caller having done it.
	/// </summary>
	public Task<User?> FindByEmailAsync(
		string email,
		CancellationToken cancellationToken = default
	) =>
		FindSingleAsync(
			$"SELECT {Columns} FROM Users WHERE Email = $email;",
			("$email", email.Trim().ToLowerInvariant()),
			cancellationToken
		);

	public async Task AddAsync(User user, CancellationToken cancellationToken = default)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = """
			INSERT INTO Users
				(Id, Email, DisplayName, PasswordHash, CreatedAt, RegisteredAt,
				 EmailVerifiedAt, DefaultCallbackUrl, WebhookSecret,
				 WebhookSecretIssuedAt)
			VALUES
				($id, $email, $displayName, $passwordHash, $createdAt, $registeredAt,
				 $emailVerifiedAt, $defaultCallbackUrl, $webhookSecret,
				 $webhookSecretIssuedAt);
			""";

		AddParameters(command, user);
		await command.ExecuteNonQueryAsync(cancellationToken);
	}

	public async Task UpdateAsync(User user, CancellationToken cancellationToken = default)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = """
			UPDATE Users SET
				Email = $email,
				DisplayName = $displayName,
				PasswordHash = $passwordHash,
				RegisteredAt = $registeredAt,
				EmailVerifiedAt = $emailVerifiedAt,
				DefaultCallbackUrl = $defaultCallbackUrl,
				WebhookSecret = $webhookSecret,
				WebhookSecretIssuedAt = $webhookSecretIssuedAt
			WHERE Id = $id;
			""";

		AddParameters(command, user);
		await command.ExecuteNonQueryAsync(cancellationToken);
	}

	private async Task<User?> FindSingleAsync(
		string sql,
		(string Name, string Value) parameter,
		CancellationToken cancellationToken
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = sql;
		command.Parameters.AddWithValue(parameter.Name, parameter.Value);

		await using var reader = await command.ExecuteReaderAsync(cancellationToken);
		return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
	}

	private static void AddParameters(SqliteCommand command, User user)
	{
		command.Parameters.AddWithValue("$id", SqliteValues.FromGuid(user.Id));
		command.Parameters.AddWithValue("$email", user.Email);
		command.Parameters.AddWithValue(
			"$displayName",
			SqliteValues.FromOptionalString(user.DisplayName)
		);
		command.Parameters.AddWithValue(
			"$passwordHash",
			SqliteValues.FromOptionalString(user.PasswordHash)
		);
		command.Parameters.AddWithValue("$createdAt", SqliteValues.FromTimestamp(user.CreatedAt));
		command.Parameters.AddWithValue(
			"$registeredAt",
			SqliteValues.FromOptionalTimestamp(user.RegisteredAt)
		);
		command.Parameters.AddWithValue(
			"$emailVerifiedAt",
			SqliteValues.FromOptionalTimestamp(user.EmailVerifiedAt)
		);
		command.Parameters.AddWithValue(
			"$defaultCallbackUrl",
			SqliteValues.FromOptionalString(user.DefaultCallbackUrl)
		);
		command.Parameters.AddWithValue(
			"$webhookSecret",
			SqliteValues.FromOptionalString(user.WebhookSecret)
		);
		command.Parameters.AddWithValue(
			"$webhookSecretIssuedAt",
			SqliteValues.FromOptionalTimestamp(user.WebhookSecretIssuedAt)
		);
	}

	private static User Map(SqliteDataReader reader) =>
		User.Rehydrate(
			SqliteValues.GetGuid(reader, 0),
			reader.GetString(1),
			SqliteValues.GetOptionalString(reader, 2),
			SqliteValues.GetOptionalString(reader, 3),
			SqliteValues.GetTimestamp(reader, 4),
			SqliteValues.GetOptionalTimestamp(reader, 5),
			SqliteValues.GetOptionalTimestamp(reader, 6),
			SqliteValues.GetOptionalString(reader, 7),
			SqliteValues.GetOptionalString(reader, 8),
			SqliteValues.GetOptionalTimestamp(reader, 9)
		);
}
