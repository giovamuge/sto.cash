using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Reconciliation;

/// <summary>
/// Finds the pending payments a notification could refer to. Kept separate
/// from <see cref="ReconciliationService"/> so the "which payments could this
/// be?" query rules and the "what do we do about it?" state rules stay
/// independently readable and testable.
/// </summary>
public sealed class PaymentCandidateResolver(
	StoCashDbContext dbContext,
	IOptions<PaymentOptions> options
)
{
	/// <summary>Exact, unconditional match — the primary mechanism.</summary>
	public Task<Payment?> FindByTokenAsync(string token, CancellationToken cancellationToken) =>
		dbContext.Payments.SingleOrDefaultAsync(
			payment => payment.Token == token,
			cancellationToken
		);

	public async Task<IReadOnlyList<Payment>> FindByIbanAsync(
		string iban,
		CancellationToken cancellationToken
	) =>
		await dbContext
			.Payments.Where(payment =>
				payment.Status == PaymentStatus.Pending && payment.ExpectedPayerIban == iban
			)
			.ToListAsync(cancellationToken);

	/// <summary>
	/// SQLite's EF Core provider only translates DateTimeOffset equality, not
	/// ordering comparisons, so the fully translatable predicates narrow the
	/// set server-side and the time window is applied in memory. The dataset
	/// is small at MVP scale, so this is not a performance concern.
	/// </summary>
	public async Task<IReadOnlyList<Payment>> FindByAmountAsync(
		decimal amount,
		string currency,
		DateTimeOffset receivedAt,
		CancellationToken cancellationToken
	)
	{
		var normalizedCurrency = currency.ToUpperInvariant();
		var since = receivedAt - options.Value.FallbackMatchWindow;

		var narrowed = await dbContext
			.Payments.Where(payment =>
				payment.Status == PaymentStatus.Pending
				&& payment.Amount == amount
				&& payment.Currency == normalizedCurrency
			)
			.ToListAsync(cancellationToken);

		var candidates = new List<Payment>(narrowed.Count);
		foreach (var payment in narrowed)
		{
			if (payment.CreatedAt >= since && payment.ExpiresAt >= receivedAt)
			{
				candidates.Add(payment);
			}
		}

		return candidates;
	}
}
