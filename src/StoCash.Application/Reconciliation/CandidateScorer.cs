using StoCash.Application.Configuration;
using StoCash.Application.Messaging;
using StoCash.Domain.Payments;

namespace StoCash.Application.Reconciliation;

/// <summary>
/// How well one pending payment explains one tokenless notification, in
/// [0, 1]: the weighted share of the notification's own signals that the
/// payment agrees with.
///
/// The denominator is fixed by the notification, not by the candidate. Every
/// candidate is therefore judged against the same evidence and their scores
/// are directly comparable — which is the whole point, since the decision that
/// follows is a comparison, not a threshold. A payment that cannot corroborate
/// a signal the notification carries scores zero for it rather than having it
/// excused, because "this notification names an IBAN and this payment expects
/// a different one" is evidence, not a gap.
///
/// Signals the notification does not carry are absent from both sides, so a
/// bare amount notification is judged on its amount instead of being marked
/// down for the four fields it never had.
/// </summary>
internal static class CandidateScorer
{
	public static double Score(
		Payment payment,
		PaymentNotification notification,
		ReconciliationOptions options
	)
	{
		var weights = options.Weights;
		var earned = 0d;
		var available = 0d;

		if (notification.Iban is { } iban)
		{
			var agrees = string.Equals(
				iban,
				payment.ExpectedPayerIban,
				StringComparison.OrdinalIgnoreCase
			);
			Accumulate(ref earned, ref available, weights.Iban, agrees ? 1 : 0);
		}

		if (notification.Amount is { } amount)
		{
			Accumulate(ref earned, ref available, weights.Amount, amount == payment.Amount ? 1 : 0);
		}

		if (notification.Currency is { } currency)
		{
			var agrees = string.Equals(
				currency,
				payment.Currency,
				StringComparison.OrdinalIgnoreCase
			);
			Accumulate(ref earned, ref available, weights.Currency, agrees ? 1 : 0);
		}

		if (notification.Reference is { } reference)
		{
			var affinity = SignalAffinity.CompareToken(reference, payment.Token);
			if (affinity is { } value)
			{
				Accumulate(ref earned, ref available, weights.Reference, value);
			}
		}

		if (Counterparty(notification) is { } name && payment.PayerName is { } expected)
		{
			var affinity = SignalAffinity.CompareNames(name, expected);
			Accumulate(ref earned, ref available, weights.Counterparty, affinity);
		}

		if (notification.TransactionDate is { } date)
		{
			Accumulate(ref earned, ref available, weights.Date, Proximity(date, payment, options));
		}

		return available <= 0 ? 0 : earned / available;
	}

	private static void Accumulate(
		ref double earned,
		ref double available,
		double weight,
		double agreement
	)
	{
		earned += weight * agreement;
		available += weight;
	}

	/// <summary>
	/// A payment is created before it is paid, so a transaction date is
	/// compared to the payment's creation and decays with distance rather than
	/// being a match or a miss.
	/// </summary>
	private static double Proximity(
		DateTimeOffset date,
		Payment payment,
		ReconciliationOptions options
	)
	{
		if (options.DateTolerance <= TimeSpan.Zero)
		{
			return 0;
		}

		var distance = (date - payment.CreatedAt).Duration();
		return Math.Max(0, 1 - (distance / options.DateTolerance));
	}

	private static string? Counterparty(PaymentNotification notification) =>
		notification.Debtor ?? notification.Beneficiary;
}
