namespace StoCash.Email.Parsing.Semantic;

/// <summary>
/// One classifier verdict: the winning label, how close the text was to it,
/// and how far ahead of the best competing label it finished.
///
/// The margin is reported separately because the two numbers say different
/// things. A high score with no margin means the text matched several labels
/// equally well — plausible, but not decided — and only the margin can tell
/// that apart from a clean win.
/// </summary>
internal readonly record struct Classification<TLabel>(TLabel Label, double Score, double Margin)
	where TLabel : struct, Enum
{
	/// <summary>
	/// Collapses score and margin into one confidence. A decided win is worth
	/// its score; an undecided one keeps most of it but never all, so a
	/// coin-flip between two labels can't present itself as certainty.
	/// </summary>
	public double Confidence(double fullCreditMargin)
	{
		if (Score <= 0)
		{
			return 0;
		}

		var credit = fullCreditMargin <= 0 ? 1 : Math.Clamp(Margin / fullCreditMargin, 0, 1);
		return Math.Clamp(Score, 0, 1) * (0.7 + (0.3 * credit));
	}
}
