using Microsoft.Data.Sqlite;
using StoCash.Domain.Identity;

namespace StoCash.Infrastructure.Persistence.Auth;

/// <summary>
/// Reads and writes the links between users and their accounts at Google,
/// GitHub or Apple. The lookup is always by (provider, subject) — the only
/// identity a provider guarantees stays put.
/// </summary>
public sealed class ExternalLoginStore(SqliteConnectionFactory connections)
{
	private const string Columns = "Id, UserId, Provider, Subject, Email, CreatedAt, LastLoginAt";

	public async Task<ExternalLogin?> FindAsync(
		AuthProvider provider,
		string subject,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText =
			$"SELECT {Columns} FROM ExternalLogins "
			+ "WHERE Provider = $provider AND Subject = $subject;";
		command.Parameters.AddWithValue("$provider", (int)provider);
		command.Parameters.AddWithValue("$subject", subject);

		await using var reader = await command.ExecuteReaderAsync(cancellationToken);
		return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
	}

	public async Task<IReadOnlyList<ExternalLogin>> ListByUserAsync(
		Guid userId,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText =
			$"SELECT {Columns} FROM ExternalLogins WHERE UserId = $userId ORDER BY CreatedAt;";
		command.Parameters.AddWithValue("$userId", SqliteValues.FromGuid(userId));

		var logins = new List<ExternalLogin>();
		await using var reader = await command.ExecuteReaderAsync(cancellationToken);
		while (await reader.ReadAsync(cancellationToken))
		{
			logins.Add(Map(reader));
		}

		return logins;
	}

	public async Task AddAsync(ExternalLogin login, CancellationToken cancellationToken = default)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = """
			INSERT INTO ExternalLogins
				(Id, UserId, Provider, Subject, Email, CreatedAt, LastLoginAt)
			VALUES
				($id, $userId, $provider, $subject, $email, $createdAt, $lastLoginAt);
			""";

		AddParameters(command, login);
		await command.ExecuteNonQueryAsync(cancellationToken);
	}

	public async Task UpdateAsync(
		ExternalLogin login,
		CancellationToken cancellationToken = default
	)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = """
			UPDATE ExternalLogins SET Email = $email, LastLoginAt = $lastLoginAt WHERE Id = $id;
			""";

		AddParameters(command, login);
		await command.ExecuteNonQueryAsync(cancellationToken);
	}

	private static void AddParameters(SqliteCommand command, ExternalLogin login)
	{
		command.Parameters.AddWithValue("$id", SqliteValues.FromGuid(login.Id));
		command.Parameters.AddWithValue("$userId", SqliteValues.FromGuid(login.UserId));
		command.Parameters.AddWithValue("$provider", (int)login.Provider);
		command.Parameters.AddWithValue("$subject", login.Subject);
		command.Parameters.AddWithValue("$email", SqliteValues.FromOptionalString(login.Email));
		command.Parameters.AddWithValue("$createdAt", SqliteValues.FromTimestamp(login.CreatedAt));
		command.Parameters.AddWithValue(
			"$lastLoginAt",
			SqliteValues.FromTimestamp(login.LastLoginAt)
		);
	}

	private static ExternalLogin Map(SqliteDataReader reader) =>
		ExternalLogin.Rehydrate(
			SqliteValues.GetGuid(reader, 0),
			SqliteValues.GetGuid(reader, 1),
			(AuthProvider)reader.GetInt32(2),
			reader.GetString(3),
			SqliteValues.GetOptionalString(reader, 4),
			SqliteValues.GetTimestamp(reader, 5),
			SqliteValues.GetTimestamp(reader, 6)
		);
}
