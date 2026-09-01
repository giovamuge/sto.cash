using StoCash.Application.Configuration;
using StoCash.Email.Parsing.Semantic;
using StoCash.Email.Parsing.Text;

namespace StoCash.Email.Parsing;

/// <summary>Which of the amounts in a message is the movement, and what the others were.</summary>
internal readonly record struct AmountPicks(
	decimal? Amount,
	string? Currency,
	decimal? Fee,
	decimal? Balance,
	double Confidence
);

/// <summary>
/// Assigns every amount a role from the words around it, then picks the one
/// that is the transaction.
///
/// The trailing context is weighted well below the leading one. What comes
/// before a number names it; what comes after it usually just continues the
/// sentence, and in "commissione di EUR 2 sul bonifico di EUR 50" that
/// continuation belongs to the *other* amount.
/// </summary>
internal static class AmountRoleResolver
{
	private const float TrailingContextWeight = 0.25f;

	/// <summary>
	/// What an amount nobody qualified is worth. Low enough that it cannot
	/// carry an automatic confirmation on its own, high enough that a
	/// one-line notification still produces something to match.
	/// </summary>
	private const double UnqualifiedConfidence = 0.4;

	public static AmountPicks Resolve(
		PrototypeClassifier<AmountRole> classifier,
		string text,
		IReadOnlyList<AmountCandidate> candidates,
		SemanticParsingOptions settings
	)
	{
		var best = default(AmountCandidate);
		var bestConfidence = 0d;
		decimal? fee = null;
		var feeScore = 0d;
		decimal? balance = null;
		var balanceScore = 0d;
		var fallback = -1;

		for (var index = 0; index < candidates.Count; index++)
		{
			var candidate = candidates[index];
			var floor = index == 0 ? 0 : candidates[index - 1].End;
			var ceiling = index + 1 == candidates.Count ? text.Length : candidates[index + 1].Start;

			var left = TextWindows.Left(text, candidate.Start, floor, settings.ContextWindow);
			var right = TextWindows.Right(text, candidate.End, ceiling, settings.ContextWindow / 3);
			var verdict = classifier.Classify(left, right, TrailingContextWeight);

			if (verdict.Score < settings.MinimumRoleScore)
			{
				if (fallback < 0)
				{
					fallback = index;
				}

				continue;
			}

			var confidence = verdict.Confidence(settings.FullCreditMargin);
			switch (verdict.Label)
			{
				case AmountRole.Transaction when confidence > bestConfidence:
					best = candidate;
					bestConfidence = confidence;
					break;
				case AmountRole.Fee when verdict.Score > feeScore:
					fee = candidate.Value;
					feeScore = verdict.Score;
					break;
				case AmountRole.Balance when verdict.Score > balanceScore:
					balance = candidate.Value;
					balanceScore = verdict.Score;
					break;
			}
		}

		if (bestConfidence > 0)
		{
			return new AmountPicks(best.Value, best.Currency, fee, balance, bestConfidence);
		}

		if (fallback < 0)
		{
			return new AmountPicks(null, null, fee, balance, 0);
		}

		var unqualified = candidates[fallback];
		return new AmountPicks(
			unqualified.Value,
			unqualified.Currency,
			fee,
			balance,
			UnqualifiedConfidence
		);
	}
}
