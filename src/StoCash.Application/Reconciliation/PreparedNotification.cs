using StoCash.Application.Messaging;

namespace StoCash.Application.Reconciliation;

/// <summary>
/// The notification-side half of scoring, normalized once. Every candidate is
/// judged against the same notification, so its reference and counterparty are
/// reduced a single time instead of once per candidate.
/// </summary>
internal sealed class PreparedNotification
{
	public PreparedNotification(PaymentNotification notification)
	{
		Notification = notification;
		CompactReference = notification.Reference is { } reference
			? SignalAffinity.Compact(reference)
			: null;
		CounterpartyWords = (notification.Debtor ?? notification.Beneficiary) is { } name
			? SignalAffinity.Words(name)
			: null;
	}

	public PaymentNotification Notification { get; }

	/// <summary>The causale reduced to uppercase letters and digits; null without one.</summary>
	public string? CompactReference { get; }

	/// <summary>The counterparty's name split into words; null when none is named.</summary>
	public HashSet<string>? CounterpartyWords { get; }
}
