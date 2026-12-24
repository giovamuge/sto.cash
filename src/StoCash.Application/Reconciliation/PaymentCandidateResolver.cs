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
public sealed partial class PaymentCandidateResolver(
	StoCashDbContext dbContext,
	IOptions<PaymentOptions> options
)
{
	/// <summary>
	/// How finely a signal dates the money: a bank books by the day. A request
	/// created later than this after the money arrived cannot be what it paid.
	/// </summary>
	private static readonly TimeSpan ArrivalPrecision = TimeSpan.FromDays(1);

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
	/// The whole filter runs in SQL, the dates included: only the payments a
	/// notification can still reach are read, however many an owner has had.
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

		var receivedAt = notification.ReceivedAt;
		var since = receivedAt - options.Value.FallbackMatchWindow;
		var until = receivedAt + ArrivalPrecision;
		// Only the bank's ledger may settle what an email left for review.
		var isBank = notification.Evidence == SettlementEvidence.Bank;

		return await dbContext
			.Payments.Where(payment =>
				payment.OwnerUserId == ownerUserId
				// Expired too: one the bank paid before it expired is still
				// this notification's (Payment.IsOpenAt).
				&& (
					payment.Status == PaymentStatus.Pending
					|| payment.Status == PaymentStatus.Expired
					|| (isBank && payment.Status == PaymentStatus.NeedsReview)
				)
				// Payment.IsOpenAt: money sent by the deadline was in time.
				&& payment.ExpiresAt >= receivedAt
				&& payment.CreatedAt < until
				&& (payment.CreatedAt >= since || payment.DueDate != null)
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
	}
}
