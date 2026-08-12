namespace StoCash.Domain.Payments;

/// <summary>
/// Every state change a payment can undergo. Split from the entity's identity
/// and creation rules so the transition table can be read on its own — this is
/// the part reconciliation and manual review depend on.
/// </summary>
public sealed partial class Payment
{
	public PaymentMatchResult TryMarkPaid(
		decimal? amount,
		string? currency,
		DateTimeOffset receivedAt,
		DateTimeOffset now
	)
	{
		if (Status == PaymentStatus.Paid)
		{
			return PaymentMatchResult.AlreadyPaid;
		}

		if (Status == PaymentStatus.Expired || (Status == PaymentStatus.Pending && now > ExpiresAt))
		{
			Status = PaymentStatus.Expired;
			return PaymentMatchResult.Expired;
		}

		if (Status != PaymentStatus.Pending)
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
		return PaymentMatchResult.Matched;
	}

	/// <summary>
	/// A fallback signal (IBAN or amount+currency) matched more than one
	/// pending payment, so it can't be trusted to auto-confirm any single
	/// one — flag it for manual confirmation instead.
	/// </summary>
	public bool FlagForReview(DateTimeOffset now)
	{
		if (Status == PaymentStatus.Pending && now > ExpiresAt)
		{
			Status = PaymentStatus.Expired;
			return false;
		}

		if (Status != PaymentStatus.Pending)
		{
			return false;
		}

		Status = PaymentStatus.NeedsReview;
		return true;
	}

	public bool ConfirmPaid(DateTimeOffset now)
	{
		if (Status != PaymentStatus.NeedsReview)
		{
			return false;
		}

		Status = PaymentStatus.Paid;
		PaidAt = now;
		return true;
	}

	public bool DismissReview(DateTimeOffset now)
	{
		if (Status != PaymentStatus.NeedsReview)
		{
			return false;
		}

		Status = now > ExpiresAt ? PaymentStatus.Expired : PaymentStatus.Pending;
		return true;
	}

	/// <summary>
	/// Records that the callback reached its destination. Kept separate from
	/// the payment's own state on purpose: whether an integrator's server
	/// answered says nothing about whether the money arrived, and conflating
	/// the two would make a failed HTTP call look like an unpaid payment.
	/// </summary>
	public void MarkCallbackNotified(DateTimeOffset now) => CallbackNotifiedAt = now;
}
