using Microsoft.EntityFrameworkCore;

namespace StoCash.Application.Payouts;

/// <summary>
/// Exactly one account is the default whenever any exist. That is enforced
/// here rather than left to the caller: two defaults would make "which account
/// does a payment with no override use" ambiguous, and none would leave every
/// such payment without a payee — the answer decides what a payer is shown.
/// </summary>
public sealed partial class PayoutAccountService
{
	/// <summary>
	/// Moves the default. Returns false when the account does not exist or
	/// belongs to someone else — indistinguishable on purpose.
	/// </summary>
	public async Task<bool> SetDefaultAsync(
		Guid ownerUserId,
		Guid accountId,
		CancellationToken cancellationToken = default
	)
	{
		var accounts = await ListAsync(ownerUserId, cancellationToken);

		if (!accounts.Any(account => account.Id == accountId))
		{
			return false;
		}

		foreach (var account in accounts)
		{
			account.MarkDefault(account.Id == accountId);
		}

		await dbContext.SaveChangesAsync(cancellationToken);
		return true;
	}

	/// <summary>
	/// Deletes an account. When it was the default, the oldest remaining one
	/// inherits the role, so deleting never leaves payments without a payee.
	/// </summary>
	public async Task<bool> DeleteAsync(
		Guid ownerUserId,
		Guid accountId,
		CancellationToken cancellationToken = default
	)
	{
		var accounts = await ListAsync(ownerUserId, cancellationToken);

		var target = accounts.FirstOrDefault(account => account.Id == accountId);
		if (target is null)
		{
			return false;
		}

		dbContext.PayoutAccounts.Remove(target);

		if (target.IsDefault)
		{
			// ListAsync returns oldest first.
			accounts.FirstOrDefault(account => account.Id != accountId)?.MarkDefault(true);
		}

		await dbContext.SaveChangesAsync(cancellationToken);

		// The bank's source goes with its last account.
		if (target.NotificationSourceId is { } source)
		{
			await removals.RemoveSourceIfUnwatchedAsync(ownerUserId, source, cancellationToken);
		}

		return true;
	}
}
