using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Banking;

namespace StoCash.Application.Banking;

/// <summary>The owner ending a connection, and tidying consents that were never finished.</summary>
public sealed partial class BankConnectionService
{
	/// <summary>Consents the owner never came back from, or already used.</summary>
	public Task<int> DeleteExpiredAuthorizationsAsync(
		DateTimeOffset now,
		CancellationToken cancellationToken = default
	) =>
		dbContext
			.BankAuthorizations.Where(authorization =>
				authorization.ExpiresAt <= now || authorization.ConsumedAt != null
			)
			.ExecuteDeleteAsync(cancellationToken);

	/// <summary>
	/// Stops reading the account. When no other account still uses its
	/// consent, the session is closed at the bank too.
	/// </summary>
	public async Task<bool> DisconnectAsync(
		Guid ownerUserId,
		Guid id,
		CancellationToken cancellationToken = default
	)
	{
		var connection = await dbContext.BankConnections.SingleOrDefaultAsync(
			candidate => candidate.Id == id && candidate.OwnerUserId == ownerUserId,
			cancellationToken
		);
		if (connection is null)
		{
			return false;
		}

		if (!connection.IsConnected)
		{
			return true;
		}

		var session = protector.IsConfigured
			? protector.Unprotect(connection.ProtectedSession)
			: null;
		connection.Disconnect(timeProvider.GetUtcNow(), BankDisconnectReason.Owner);
		await dbContext.SaveChangesAsync(cancellationToken);

		var stillUsed = await dbContext.BankConnections.AnyAsync(
			other => other.ConsentId == connection.ConsentId && other.DisconnectedAt == null,
			cancellationToken
		);
		if (!stillUsed && session is not null)
		{
			await feed.CloseSessionAsync(session, cancellationToken);
		}

		return true;
	}
}
