namespace StoCash.Application.Configuration;

/// <summary>
/// How much each agreeing signal counts when ranking the pending payments a
/// tokenless notification could refer to. Only the signals both sides actually
/// carry are scored, and the total is divided by the weight of those signals —
/// so a notification carrying nothing but an amount is judged on its amount,
/// not penalised for the IBAN it never had.
///
/// The sto.cash token is deliberately absent: a token is not one signal among
/// several, it short-circuits the whole ranking (see ReconciliationService).
/// </summary>
public sealed class MatchWeights
{
	public double Iban { get; set; } = 3.0;

	public double Amount { get; set; } = 2.5;

	/// <summary>
	/// A degraded token found inside the causale rather than by the exact
	/// pattern — strong, but not proof the way a clean token is.
	/// </summary>
	public double Reference { get; set; } = 2.0;

	public double Counterparty { get; set; } = 1.5;

	public double Date { get; set; } = 1.0;

	public double Currency { get; set; } = 0.5;
}
