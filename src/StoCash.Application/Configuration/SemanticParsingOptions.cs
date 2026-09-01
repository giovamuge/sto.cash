namespace StoCash.Application.Configuration;

/// <summary>
/// Tuning for the semantic half of notification parsing: how strong a
/// similarity has to be before it counts as an interpretation rather than
/// noise, and how much text around a candidate is read to interpret it.
///
/// Every value is a threshold on a cosine similarity in [0, 1], so raising one
/// makes the parser quieter and more conservative, never wrong in a new way —
/// the deterministic extraction underneath is unaffected.
/// </summary>
public sealed class SemanticParsingOptions
{
	public const string SectionName = "Parsing:Semantic";

	/// <summary>
	/// Turns the semantic pass off entirely, leaving the deterministic parser
	/// to answer on its own.
	/// </summary>
	public bool Enabled { get; set; } = true;

	/// <summary>Below this similarity an amount or date candidate gets no role.</summary>
	public double MinimumRoleScore { get; set; } = 0.22;

	/// <summary>Below this similarity the message gets no transaction kind.</summary>
	public double MinimumKindScore { get; set; } = 0.22;

	/// <summary>
	/// The lead over the runner-up label at which a classification is credited
	/// in full. Smaller leads scale the resulting confidence down rather than
	/// discarding it, so a close call is reported as a close call.
	/// </summary>
	public double FullCreditMargin { get; set; } = 0.12;

	/// <summary>
	/// How many characters before a candidate are read as its context. The
	/// window is additionally cut at the previous sentence boundary and at the
	/// previous candidate, so "commissione di EUR 2 sul bonifico di EUR 50"
	/// gives each amount only the words that actually qualify it.
	/// </summary>
	public int ContextWindow { get; set; } = 90;
}
