namespace StoCash.Domain.Payments;

/// <summary>
/// Every state change a payment can undergo. Split from the entity's identity
/// and creation rules so the transition table can be read on its own — this is
/// the part reconciliation and manual review depend on.
///
/// Whether a notification came in time is judged by when the bank sent it,
/// never by when StoCash got round to processing it (owner's decision,
/// 2026-11-03): money that arrived before the deadline arrived in time, and a
/// worker outage or a retry must not turn it into an expired request. A
/// request already marked Expired is therefore still settled — or flagged —
/// by a notification the bank sent before it expired.
/// </summary>
public sealed partial class Payment
{
	/// <param name="receivedAt">When the bank's notification was sent.</param>
	/// <param name="evidence">
	/// What the signal is. The bank's own ledger outranks an email: it may
	/// settle a payment an email left for review, and it confirms one an email
	/// already settled — recorded as the stronger evidence, with no new event.
	/// </param>
	public PaymentMatchResult TryMarkPaid(
		decimal? amount,
		string? currency,
		DateTimeOffset receivedAt,
		SettlementEvidence evidence = SettlementEvidence.Email
	)
	{
		if (Status == PaymentStatus.Paid)
		{
			if (evidence == SettlementEvidence.Bank && Evidence == SettlementEvidence.Email)
			{
				Evidence = SettlementEvidence.Bank;
			}

			return PaymentMatchResult.AlreadyPaid;
		}

		if (!IsOpenAt(receivedAt))
		{
			return ExpireIfOpen(receivedAt)
				? PaymentMatchResult.Expired
				: PaymentMatchResult.NotPending;
		}

		var settleable =
			Status is PaymentStatus.Pending or PaymentStatus.Expired
			|| (Status == PaymentStatus.NeedsReview && evidence == SettlementEvidence.Bank);
		if (!settleable)
		{
			return PaymentMatchResult.NotPending;
		}

		if (amount is not null && amount.Value != Amount)
		{
			return PaymentMatchResult.AmountMismatch;
		}

		if (
			currency is not null
			&& !string.Equals(currency, Currency, StringComparison.OrdinalIgnoreCase)
		)
		{
			return PaymentMatchResult.CurrencyMismatch;
		}

		Status = PaymentStatus.Paid;
		PaidAt = receivedAt;
		Evidence = evidence;
		QueueCallback(PaymentEventType.Paid, receivedAt);
		return PaymentMatchResult.Matched;
	}

	/// <summary>
	/// A fallback signal (IBAN or amount+currency) matched more than one
	/// pending payment, so it can't be trusted to auto-confirm any single
	/// one — flag it for manual confirmation instead.
	/// </summary>
	/// <param name="receivedAt">When the bank's notification was sent.</param>
	public bool FlagForReview(DateTimeOffset receivedAt)
	{
		if (!IsOpenAt(receivedAt))
		{
			ExpireIfOpen(receivedAt);
			return false;
		}

		if (Status is not (PaymentStatus.Pending or PaymentStatus.Expired))
		{
			return false;
		}

		Status = PaymentStatus.NeedsReview;
		QueueCallback(PaymentEventType.NeedsReview, receivedAt);
		return true;
	}

	/// <summary>Whether money sent at that moment was in time for this request.</summary>
	public bool IsOpenAt(DateTimeOffset moment) => moment <= ExpiresAt;

	/// <returns>Whether the request was still waiting for its money (and now has expired).</returns>
	private bool ExpireIfOpen(DateTimeOffset now)
	{
		if (Status is not (PaymentStatus.Pending or PaymentStatus.Expired))
		{
			return false;
		}

		if (Status == PaymentStatus.Pending)
		{
			QueueCallback(PaymentEventType.Expired, now);
		}

		Status = PaymentStatus.Expired;
		return true;
	}
}
