using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Payouts;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Payouts;

/// <summary>
/// The accounts a user can be paid into.
///
/// Exactly one is the default. That is enforced here rather than left to the
/// caller: two defaults would make "which account does a payment with no
/// override use" ambiguous, and the answer decides what a payer is shown.
/// </summary>
public sealed class PayoutAccountService(StoCashDbContext dbContext, TimeProvider timeProvider)
{
	public async Task<IReadOnlyList<PayoutAccount>> ListAsync(
		Guid ownerUserId,
		CancellationToken cancellationToken = default
	)
	{
		var accounts = await dbContext
			.PayoutAccounts.Where(account => account.OwnerUserId == ownerUserId)
			.ToListAsync(cancellationToken);

		// Client-side: SQLite/EF Core cannot translate ORDER BY on a
		// DateTimeOffset column.
		accounts.Sort(static (left, right) => left.CreatedAt.CompareTo(right.CreatedAt));

		return accounts;
	}

	public async Task<PayoutAccount> CreateAsync(
		Guid ownerUserId,
		string displayName,
		string? iban,
		string? holderName,
		string? bic,
		string? payPalHandle,
		string? satispayHandle,
		CancellationToken cancellationToken = default
	)
	{
		var existing = await ListAsync(ownerUserId, cancellationToken);

		var account = PayoutAccount.Create(
			ownerUserId,
			displayName,
			timeProvider.GetUtcNow(),
			iban,
			holderName,
			bic,
			payPalHandle,
			satispayHandle,
			// The first account is the default by definition: an account set
			// that has no default would leave every payment without a payee.
			isDefault: existing.Count == 0
		);

		dbContext.PayoutAccounts.Add(account);
		await dbContext.SaveChangesAsync(cancellationToken);

		return account;
	}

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
		var accounts = await dbContext
			.PayoutAccounts.Where(account => account.OwnerUserId == ownerUserId)
			.ToListAsync(cancellationToken);

		var target = accounts.Find(account => account.Id == accountId);
		if (target is null)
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

	public async Task<bool> DeleteAsync(
		Guid ownerUserId,
		Guid accountId,
		CancellationToken cancellationToken = default
	)
	{
		var deleted = await dbContext
			.PayoutAccounts.Where(account =>
				account.Id == accountId && account.OwnerUserId == ownerUserId
			)
			.ExecuteDeleteAsync(cancellationToken);

		return deleted > 0;
	}

	/// <summary>
	/// The account a payer should be shown: the one the payment names, or the
	/// owner's default when it names none.
	/// </summary>
	public async Task<PayoutAccount?> ResolveForPaymentAsync(
		Guid ownerUserId,
		Guid? payoutAccountId,
		CancellationToken cancellationToken = default
	)
	{
		if (payoutAccountId is { } id)
		{
			return await dbContext.PayoutAccounts.SingleOrDefaultAsync(
				account => account.Id == id && account.OwnerUserId == ownerUserId,
				cancellationToken
			);
		}

		return await dbContext.PayoutAccounts.SingleOrDefaultAsync(
			account => account.OwnerUserId == ownerUserId && account.IsDefault,
			cancellationToken
		);
	}
}
