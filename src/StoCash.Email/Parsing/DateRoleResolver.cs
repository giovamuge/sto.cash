using StoCash.Application.Configuration;
using StoCash.Email.Parsing.Semantic;
using StoCash.Email.Parsing.Text;

namespace StoCash.Email.Parsing;

/// <summary>
/// Picks the date that belongs to the movement out of the several a
/// notification carries. Same shape as the amount resolver, and for the same
/// reason: a deadline, a statement period and an execution date are identical
/// as text and only differ in what introduces them.
///
/// When nothing introduces a date at all, none is returned rather than the
/// first one. Reconciliation already has a date it can trust — when the mail
/// arrived — so a guess here would replace a reliable signal with a worse one.
/// </summary>
internal static class DateRoleResolver
{
	private const float TrailingContextWeight = 0.25f;

	public static DateTimeOffset? Resolve(
		PrototypeClassifier<DateRole> classifier,
		string text,
		IReadOnlyList<DateCandidate> candidates,
		SemanticParsingOptions settings
	)
	{
		DateTimeOffset? best = null;
		var bestScore = 0d;

		for (var index = 0; index < candidates.Count; index++)
		{
			var candidate = candidates[index];
			var floor = index == 0 ? 0 : candidates[index - 1].End;
			var ceiling = index + 1 == candidates.Count ? text.Length : candidates[index + 1].Start;

			var left = TextWindows.Left(text, candidate.Start, floor, settings.ContextWindow);
			var right = TextWindows.Right(text, candidate.End, ceiling, settings.ContextWindow / 3);
			var verdict = classifier.Classify(left, right, TrailingContextWeight);

			if (verdict.Label != DateRole.Transaction || verdict.Score < settings.MinimumRoleScore)
			{
				continue;
			}

			if (verdict.Score > bestScore)
			{
				bestScore = verdict.Score;
				best = candidate.Value;
			}
		}

		return best;
	}
}
