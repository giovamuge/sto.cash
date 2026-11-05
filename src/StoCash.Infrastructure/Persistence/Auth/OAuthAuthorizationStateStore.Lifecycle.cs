using StoCash.Domain.Identity;

namespace StoCash.Infrastructure.Persistence.Auth;

// Spending an attempt, and sweeping the ones nobody came back to.
public sealed partial class OAuthAuthorizationStateStore
{
	/// <summary>
	/// Finds the attempt a provider's callback echoes back and spends it, or
	/// returns null when it cannot be redeemed: unknown, expired, already
	/// used, issued for another provider or for another purpose. The provider
	/// check stops a state issued for one provider being replayed against
	/// another's callback; the purpose check stops a mailbox grant's state
	/// from signing anyone in. The row is spent before the caller exchanges
	/// the code, so a slow or failing provider cannot leave it open to a
	/// second attempt, and of two callbacks at once only the first wins.
	/// </summary>
	public async Task<OAuthAuthorizationState?> RedeemAsync(
		string state,
		AuthProvider provider,
		OAuthPurpose purpose,
		DateTimeOffset now,
		CancellationToken cancellationToken = default
	)
	{
		if (!CredentialToken.TryHash(state, out var stateHash))
		{
			return null;
		}

		var pending = await FindByStateHashAsync(stateHash, cancellationToken);
		if (
			pending is null
			|| pending.Provider != provider
			|| pending.Purpose != purpose
			|| !pending.TryConsume(now)
			|| !await ConsumeAsync(pending, cancellationToken)
		)
		{
			return null;
		}

		return pending;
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
}
