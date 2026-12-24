using Microsoft.EntityFrameworkCore;
using StoCash.Application.Messaging;
using StoCash.Domain.Payments;

namespace StoCash.Application.Reconciliation;

// The payments a bank credit may already have been counted for.
public sealed partial class PaymentCandidateResolver
{
	/// <summary>How long after an email a bank may still book the same transfer: a long weekend.</summary>
	private static readonly TimeSpan BookingDelay = TimeSpan.FromDays(7);

	/// <summary>
	/// This owner's payments of exactly this amount, settled around this
	/// credit's day by something other than the bank's ledger: the credit may
	/// be the very transfer that settled one of them.
	/// </summary>
	public async Task<IReadOnlyList<Payment>> FindSettledAsync(
		Guid ownerUserId,
		PaymentNotification notification,
		CancellationToken cancellationToken
	)
	{
		var amount = notification.Amount;
		var currency = notification.Currency?.ToUpperInvariant();
		if (amount is null || currency is null)
		{
			return [];
		}

		var until = notification.ReceivedAt + ArrivalPrecision;
		var since = notification.ReceivedAt - BookingDelay;
		return await dbContext
			.Payments.Where(payment =>
				payment.OwnerUserId == ownerUserId
				&& payment.Status == PaymentStatus.Paid
				&& payment.Evidence != SettlementEvidence.Bank
				&& payment.Amount == amount
				&& payment.Currency == currency
				&& payment.CreatedAt < until
				&& payment.PaidAt >= since
			)
			.ToListAsync(cancellationToken);
	}
}
