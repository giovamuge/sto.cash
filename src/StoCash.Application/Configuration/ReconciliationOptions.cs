namespace StoCash.Application.Configuration;

/// <summary>
/// The gates a tokenless notification has to clear before it may settle a
/// payment by itself, and the ones that send an otherwise-good match to manual
/// review instead. All configurable: what counts as "reliable enough" is an
/// operational judgement, not a property of the code.
/// </summary>
public sealed class ReconciliationOptions
{
	public const string SectionName = "Reconciliation";

	/// <summary>
	/// The weighted agreement a candidate needs before it can be confirmed at
	/// all. 1.0 means every comparable signal agreed.
	/// </summary>
	public double MinimumScore { get; set; } = 0.55;

	/// <summary>
	/// How far ahead of the runner-up the winner has to be. Without this a
	/// notification matching two payments equally well would settle whichever
	/// the database happened to return first.
	/// </summary>
	public double MinimumMargin { get; set; } = 0.15;

	/// <summary>
	/// Below this overall interpretation confidence nothing is auto-confirmed;
	/// a matching payment is flagged for review instead of settled.
	/// </summary>
	public double MinimumInterpretationConfidence { get; set; } = 0.35;

	/// <summary>
	/// How sure the kind classification has to be before it is allowed to stop
	/// a confirmation. Under it the kind is treated as no opinion, so a
	/// misclassification can only ever cost a manual confirmation, never a
	/// wrongly settled payment.
	/// </summary>
	public double KindBlockConfidence { get; set; } = 0.45;

	/// <summary>
	/// How far a notification's transaction date may sit from a payment's
	/// creation before it stops corroborating it.
	/// </summary>
	public TimeSpan DateTolerance { get; set; } = TimeSpan.FromDays(3);

	public MatchWeights Weights { get; set; } = new();
}
