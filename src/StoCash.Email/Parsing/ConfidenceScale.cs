using StoCash.Application.Messaging;

namespace StoCash.Email.Parsing;

/// <summary>
/// Turns per-field confidences into the single number reconciliation gates on.
///
/// The amount dominates, then the kind: those are the two fields that decide
/// whether a payment may be settled at all, and a notification whose amount is
/// a guess is not rescued by having found a name. The counterparty and the
/// reference contribute, but only enough to separate a well-understood message
/// from a barely-understood one.
///
/// Counterparty and reference confidences are fixed rather than modelled. Both
/// come from a cue that either matched or did not; there is no similarity to
/// grade, and inventing a score for a binary outcome would only obscure that.
/// </summary>
internal static class ConfidenceScale
{
	public const double LabelledCue = 0.85;
	public const double InlineCue = 0.6;
	public const double ExplicitField = 0.9;

	/// <summary>What a deterministic, exactly-labelled extraction is worth.</summary>
	public const double Deterministic = 0.95;

	public static NotificationConfidence Combine(
		double kind,
		double amount,
		double counterparty,
		double reference
	)
	{
		var overall = (0.55 * amount) + (0.25 * kind) + (0.10 * counterparty) + (0.10 * reference);

		return new NotificationConfidence(
			Math.Clamp(overall, 0, 1),
			Math.Clamp(kind, 0, 1),
			Math.Clamp(amount, 0, 1),
			Math.Clamp(counterparty, 0, 1),
			Math.Clamp(reference, 0, 1)
		);
	}
}
