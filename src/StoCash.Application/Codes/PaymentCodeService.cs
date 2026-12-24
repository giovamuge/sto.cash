using Microsoft.EntityFrameworkCore;
using StoCash.Application.Paging;
using StoCash.Application.Validation;
using StoCash.Domain.Codes;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Codes;

/// <summary>
/// Payment codes, as their owner manages them. Every lookup is scoped to the
/// owner, and one belonging to someone else answers as missing. Codes are
/// switched off rather than deleted: payments already created point at them.
/// </summary>
public sealed class PaymentCodeService(StoCashDbContext dbContext, TimeProvider timeProvider)
{
	public async Task<Validated<PaymentCode>> TryCreateAsync(
		Guid ownerUserId,
		string code,
		PaymentCodeTerms terms,
		bool isActive = true,
		CancellationToken cancellationToken = default
	)
	{
		if (await IsTakenAsync(ownerUserId, code, null, cancellationToken))
		{
			return Validated<PaymentCode>.Invalid(Taken(code));
		}

		return await Validated.RunAsync(async () =>
		{
			var created = PaymentCode.Create(
				ownerUserId,
				code,
				terms,
				timeProvider.GetUtcNow(),
				isActive
			);
			dbContext.PaymentCodes.Add(created);
			await dbContext.SaveChangesAsync(cancellationToken);
			return created;
		});
	}

	/// <returns>Null when the code is not the owner's.</returns>
	public async Task<Validated<PaymentCode>?> TryUpdateAsync(
		Guid ownerUserId,
		Guid id,
		string code,
		PaymentCodeTerms terms,
		bool isActive,
		CancellationToken cancellationToken = default
	)
	{
		var existing = await GetAsync(ownerUserId, id, cancellationToken);
		if (existing is null)
		{
			return null;
		}

		if (await IsTakenAsync(ownerUserId, code, id, cancellationToken))
		{
			return Validated<PaymentCode>.Invalid(Taken(code));
		}

		return await Validated.RunAsync(async () =>
		{
			existing.Update(code, terms, isActive, timeProvider.GetUtcNow());
			await dbContext.SaveChangesAsync(cancellationToken);
			return existing;
		});
	}

	public Task<PaymentCode?> GetAsync(
		Guid ownerUserId,
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		dbContext.PaymentCodes.SingleOrDefaultAsync(
			code => code.Id == id && code.OwnerUserId == ownerUserId,
			cancellationToken
		);

	/// <summary>The owner's codes, newest first.</summary>
	public Task<Page<PaymentCode>> ListAsync(
		Guid ownerUserId,
		PageRequest page = default,
		CancellationToken cancellationToken = default
	)
	{
		var query = dbContext
			.PaymentCodes.AsNoTracking()
			.Where(code => code.OwnerUserId == ownerUserId);

		if (page.After is { } cursor)
		{
			var at = cursor.Instant;
			var after = cursor.Id;
			query = query.Where(code =>
				code.CreatedAt < at || (code.CreatedAt == at && code.Id.CompareTo(after) < 0)
			);
		}

		return query
			.OrderByDescending(code => code.CreatedAt)
			.ThenByDescending(code => code.Id)
			.ToPageAsync(page, code => PageCursor.At(code.CreatedAt, code.Id), cancellationToken);
	}

	private Task<bool> IsTakenAsync(
		Guid ownerUserId,
		string code,
		Guid? exceptId,
		CancellationToken cancellationToken
	)
	{
		var normalized = PaymentCodeValue.Normalize(code);
		return normalized is null
			? Task.FromResult(false)
			: dbContext.PaymentCodes.AnyAsync(
				existing =>
					existing.OwnerUserId == ownerUserId
					&& existing.Code == normalized
					&& existing.Id != exceptId,
				cancellationToken
			);
	}

	private static string Taken(string code) =>
		$"You already have a code named {code.Trim().ToUpperInvariant()}.";
}
