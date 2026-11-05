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

		// In two saves, the old default cleared before the new one is set: the
		// database allows one default per owner, and one UPDATE at a time.
		await using var transaction = await dbContext.Database.BeginTransactionAsync(
			cancellationToken
		);
		foreach (var account in accounts)
		{
			if (account.Id != accountId)
			{
				account.MarkDefault(false);
			}
		}
		await dbContext.SaveChangesAsync(cancellationToken);

		accounts.Single(account => account.Id == accountId).MarkDefault(true);
		await dbContext.SaveChangesAsync(cancellationToken);
		await transaction.CommitAsync(cancellationToken);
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

		// The default goes before its heir is named: one default per owner.
		await using (
			var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken)
		)
		{
			dbContext.PayoutAccounts.Remove(target);
			await dbContext.SaveChangesAsync(cancellationToken);

			if (target.IsDefault)
			{
				// ListAsync returns oldest first.
				accounts.FirstOrDefault(account => account.Id != accountId)?.MarkDefault(true);
				await dbContext.SaveChangesAsync(cancellationToken);
			}

			await transaction.CommitAsync(cancellationToken);
		}

		// The bank's source goes with its last account.
		if (target.NotificationSourceId is { } source)
		{
			await removals.RemoveSourceIfUnwatchedAsync(ownerUserId, source, cancellationToken);
		}

		return true;
	}
}
