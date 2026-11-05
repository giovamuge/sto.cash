using Microsoft.EntityFrameworkCore;
using StoCash.Application.Mailboxes;
using StoCash.Application.Validation;
using StoCash.Domain.Payouts;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Payouts;

/// <summary>
/// The accounts a user can be paid into.
///
/// Exactly one is the default whenever any exist. The operations that could
/// break that — moving it, deleting an account — live in
/// <c>PayoutAccountService.Default.cs</c>.
/// </summary>
public sealed partial class PayoutAccountService(
	StoCashDbContext dbContext,
	TimeProvider timeProvider,
	MailboxRemovalService removals
)
{
	public async Task<IReadOnlyList<PayoutAccount>> ListAsync(
		Guid ownerUserId,
		CancellationToken cancellationToken = default
	)
	{
		return await dbContext
			.PayoutAccounts.Where(account => account.OwnerUserId == ownerUserId)
			.OrderBy(account => account.CreatedAt)
			.ThenBy(account => account.Id)
			.ToListAsync(cancellationToken);
	}

	/// <summary>The same, with input a domain guard refuses returned as a result instead of thrown.</summary>
	public Task<Validated<PayoutAccount>> TryCreateAsync(
		Guid ownerUserId,
		string displayName,
		PayoutDetails details,
		CancellationToken cancellationToken = default
	) =>
		Validated.RunAsync(() => CreateAsync(ownerUserId, displayName, details, cancellationToken));

	/// <summary>The same as <see cref="UpdateAsync"/>, with refused input returned as a result.</summary>
	public Task<Validated<PayoutAccount?>> TryUpdateAsync(
		Guid ownerUserId,
		Guid accountId,
		string displayName,
		PayoutDetails details,
		CancellationToken cancellationToken = default
	) =>
		Validated.RunAsync(() =>
			UpdateAsync(ownerUserId, accountId, displayName, details, cancellationToken)
		);

	public async Task<PayoutAccount> CreateAsync(
		Guid ownerUserId,
		string displayName,
		PayoutDetails details,
		CancellationToken cancellationToken = default
	)
	{
		var hasAny = await dbContext.PayoutAccounts.AnyAsync(
			account => account.OwnerUserId == ownerUserId,
			cancellationToken
		);

		var account = PayoutAccount.Create(
			ownerUserId,
			displayName,
			timeProvider.GetUtcNow(),
			details,
			// The first account is the default by definition: an account set
			// that has no default would leave every payment without a payee.
			isDefault: !hasAny
		);

		dbContext.PayoutAccounts.Add(account);
		try
		{
			await dbContext.SaveChangesAsync(cancellationToken);
		}
		catch (DbUpdateException ex) when (account.IsDefault && ex.IsUniqueViolation())
		{
			// Another first account was created at the same moment and took
			// the default; this one is simply not it.
			account.MarkDefault(false);
			await dbContext.SaveChangesAsync(cancellationToken);
		}

		return account;
	}

	/// <summary>
	/// Edits an account in place, so fixing a typo in an IBAN never means
	/// deleting the account and losing its place as the default. Null when it
	/// does not exist or belongs to someone else.
	/// </summary>
	public async Task<PayoutAccount?> UpdateAsync(
		Guid ownerUserId,
		Guid accountId,
		string displayName,
		PayoutDetails details,
		CancellationToken cancellationToken = default
	)
	{
		var account = await dbContext.PayoutAccounts.SingleOrDefaultAsync(
			candidate => candidate.Id == accountId && candidate.OwnerUserId == ownerUserId,
			cancellationToken
		);

		if (account is null)
		{
			return null;
		}

		account.Update(displayName, details);
		await dbContext.SaveChangesAsync(cancellationToken);
		return account;
	}

	/// <summary>
	/// The account a payer should be shown: the one the payment names, or the
	/// owner's default when it names none. Read-only: it only describes the
	/// account to someone who cannot change it.
	/// </summary>
	public async Task<PayoutAccount?> ResolveForPaymentAsync(
		Guid ownerUserId,
		Guid? payoutAccountId,
		CancellationToken cancellationToken = default
	)
	{
		if (payoutAccountId is { } id)
		{
			return await dbContext
				.PayoutAccounts.AsNoTracking()
				.SingleOrDefaultAsync(
					account => account.Id == id && account.OwnerUserId == ownerUserId,
					cancellationToken
				);
		}

		return await dbContext
			.PayoutAccounts.AsNoTracking()
			.SingleOrDefaultAsync(
				account => account.OwnerUserId == ownerUserId && account.IsDefault,
				cancellationToken
			);
	}
}
