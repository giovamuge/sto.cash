namespace StoCash.Domain.Payments;

/// <summary>The owner's answer to a payment left for review.</summary>
public sealed partial class Payment
{
	public bool ConfirmPaid(DateTimeOffset now)
	{
		if (Status != PaymentStatus.NeedsReview)
		{
			return false;
		}

		Status = PaymentStatus.Paid;
		PaidAt = now;
		Evidence = SettlementEvidence.Manual;
		QueueCallback(PaymentEventType.Paid, now);
		return true;
	}

	public bool DismissReview(DateTimeOffset now)
	{
		if (Status != PaymentStatus.NeedsReview)
		{
			return false;
		}

		if (now > ExpiresAt)
		{
			Status = PaymentStatus.Expired;
			QueueCallback(PaymentEventType.Expired, now);
		}
		else
		{
			Status = PaymentStatus.Pending;
			CancelCallback();
		}

		return true;
	}
}
