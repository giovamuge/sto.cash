namespace StoCash.Application.Messaging;

/// <summary>
/// How much of a parsed notification can be trusted, in [0, 1], overall and
/// per field. Reconciliation reads these to decide between confirming a
/// payment automatically, handing it to a human, or leaving it alone; the
/// thresholds themselves live in
/// <see cref="Configuration.ReconciliationOptions"/> so an operator can move
/// them without a code change.
///
/// A field that was not extracted at all scores 0 — "absent" and "present but
/// unreliable" are the same thing to a matcher, and both must stay out of an
/// automatic confirmation on their own.
/// </summary>
public readonly record struct NotificationConfidence(
	double Overall,
	double Kind,
	double Amount,
	double Counterparty,
	double Reference
)
{
	/// <summary>
	/// What an exact, deterministic extraction reports: a labelled field or an
	/// exact token match is not a guess, so nothing about it is discounted.
	/// This is the default for a <see cref="PaymentNotification"/>, which keeps
	/// every existing producer — and the token path — behaving as before.
	/// </summary>
	public static NotificationConfidence Certain { get; } = new(1, 1, 1, 1, 1);

	public static NotificationConfidence None { get; } = new(0, 0, 0, 0, 0);
}
