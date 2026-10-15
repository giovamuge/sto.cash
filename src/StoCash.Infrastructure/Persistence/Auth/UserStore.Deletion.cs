namespace StoCash.Infrastructure.Persistence.Auth;

/// <summary>
/// Deleting an account outright — not deactivating it. Sessions, API keys,
/// external logins and pending verification tokens go with the row: every one
/// of those tables references Users ON DELETE CASCADE, and the connection
/// factory turns foreign keys on for every connection.
/// </summary>
public sealed partial class UserStore
{
	/// <returns>False when there was no such account (already deleted).</returns>
	public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
	{
		await using var connection = await connections.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		command.CommandText = "DELETE FROM Users WHERE Id = $id;";
		command.Parameters.AddWithValue("$id", SqliteValues.FromGuid(id));

		return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
	}
}
