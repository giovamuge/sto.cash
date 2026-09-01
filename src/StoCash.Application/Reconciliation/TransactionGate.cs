using StoCash.Application.Configuration;
using StoCash.Application.Messaging;

namespace StoCash.Application.Reconciliation;

/// <summary>What a notification is allowed to do to a payment it matches.</summary>
public enum ConfirmationGate
{
	/// <summary>Settle it, if the match itself holds up.</summary>
	Confirm,

	/// <summary>Match it, but hand the last step to a person.</summary>
	Review,

	/// <summary>Not a payment event at all; do not touch anything.</summary>
	Ignore,
}

/// <summary>
/// Decides, from the interpretation alone, how far a notification may go.
///
/// This is where "understood the words" turns into "allowed to spend a
/// payment". A debit, a fee, a rejection and a balance notice can all carry an
/// amount that matches a pending payment exactly; nothing in the numbers
/// distinguishes them, and before the semantic pass existed all four would
/// have settled it.
///
/// A misread kind can only ever cost a manual confirmation. Blocking requires
/// the classification to be confident, an unrecognised kind means no opinion,
/// and the strictest verdict short of Ignore still flags the payment rather
/// than dropping it — so the failure mode is a human being asked, never a
/// payment silently lost or wrongly settled.
/// </summary>
public static class TransactionGate
{
	public static ConfirmationGate Evaluate(
		PaymentNotification notification,
		ReconciliationOptions options
	)
	{
		var confident = notification.Confidence.Kind >= options.KindBlockConfidence;

		if (confident && notification.Kind is TransactionKind.NotATransaction)
		{
			return ConfirmationGate.Ignore;
		}

		if (confident && notification.Kind is TransactionKind.BalanceUpdate)
		{
			return ConfirmationGate.Ignore;
		}

		if (confident && IsNotAnIncomingPayment(notification.Kind))
		{
			return ConfirmationGate.Review;
		}

		return notification.Confidence.Overall < options.MinimumInterpretationConfidence
			? ConfirmationGate.Review
			: ConfirmationGate.Confirm;
	}

	/// <summary>
	/// A refund is money moving, and it may well be money arriving — but it is
	/// not somebody paying an invoice, so it asks rather than decides.
	/// </summary>
	private static bool IsNotAnIncomingPayment(TransactionKind kind) =>
		kind
			is TransactionKind.Debit
				or TransactionKind.Fee
				or TransactionKind.Rejected
				or TransactionKind.Refund;
}
