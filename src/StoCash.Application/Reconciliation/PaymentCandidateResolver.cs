using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Application.Messaging;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Reconciliation;

/// <summary>
/// Finds the pending payments a notification could refer to. Kept separate
/// from <see cref="ReconciliationService"/> so the "which payments could this
/// be?" query rules and the "what do we do about it?" state rules stay
/// independently readable and testable.
///
/// The tokenless search takes an owner and filters on it. That is not a
/// convenience: amount+currency and IBAN are shapes many customers' payments
/// share, so an unscoped search lets a notification arriving for one account
/// confirm — or flag for review — a payment belonging to someone else. The
/// token lookup is deliberately not scoped, because a token is globally unique
/// and is itself the proof.
///
/// The IBAN and amount signals produce one candidate set rather than two
/// ordered tiers. Ranking them together is what lets an exact amount pick the
/// right payment out of several sharing an IBAN, which a tier that returned
/// first would have sent to manual review instead.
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

	/// <summary>
	/// Every pending payment of this owner that a tokenless notification could
	/// plausibly refer to: matching the IBAN it names, or matching its
	/// amount and currency exactly. Ranking happens afterwards, in
	/// <see cref="CandidateScorer"/>.
	///
	/// SQLite's EF Core provider only translates DateTimeOffset equality, not
	/// ordering comparisons, so the fully translatable predicates narrow the
	/// set server-side and the freshness window is applied in memory. The
	/// dataset is small at MVP scale, so this is not a performance concern.
	/// </summary>
	public async Task<IReadOnlyList<Payment>> FindCandidatesAsync(
		Guid ownerUserId,
		PaymentNotification notification,
		CancellationToken cancellationToken
	)
	{
		var iban = notification.Iban;
		var amount = notification.Amount;
		var currency = notification.Currency?.ToUpperInvariant();

		if (iban is null && (amount is null || currency is null))
		{
			return [];
		}

		var narrowed = await dbContext
			.Payments.Where(payment =>
				payment.OwnerUserId == ownerUserId
				// Expired too: one the bank paid before it expired is still
				// this notification's (Payment.IsOpenAt, below).
				&& (
					payment.Status == PaymentStatus.Pending
					|| payment.Status == PaymentStatus.Expired
				)
				&& (
					(iban != null && payment.ExpectedPayerIban == iban)
					|| (
						amount != null
						&& currency != null
						&& payment.Amount == amount
						&& payment.Currency == currency
					)
				)
			)
			.ToListAsync(cancellationToken);

		var since = notification.ReceivedAt - options.Value.FallbackMatchWindow;

		var candidates = new List<Payment>(narrowed.Count);
		foreach (var payment in narrowed)
		{
			var fresh = payment.CreatedAt >= since || payment.DueDate is not null;
			if (fresh && payment.IsOpenAt(notification.ReceivedAt))
			{
				candidates.Add(payment);
			}
		}

		return candidates;
	}
}
