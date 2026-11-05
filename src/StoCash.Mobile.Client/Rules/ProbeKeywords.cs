using StoCash.Domain.Mailboxes;

namespace StoCash.Mobile.Client.Rules;

public enum ProbeKeywordProblem
{
	/// <summary>A filter by words has nothing to look for without them.</summary>
	Required,

	/// <summary>More phrases than the API takes, or one longer than a line it accepts.</summary>
	TooLong,
}

/// <summary>
/// The words the owner's filter looks for, which the test mail then carries —
/// the console's lib/mailboxes/probe-keywords.ts, tested with the same cases.
/// The limits are the domain's own (five phrases of sixty characters, each one
/// line), so the owner is told before the round trip rather than by the API.
/// </summary>
public static class ProbeKeywords
{
	/// <summary>One phrase per line, each trimmed; blank lines dropped.</summary>
	public static List<string> Read(string? text) =>
		[
			.. (text ?? string.Empty)
				.Split('\n')
				.Select(line => line.Trim())
				.Where(line => line.Length > 0),
		];

	/// <summary>
	/// What is wrong with the phrases, if anything. <paramref name="required"/>
	/// is for a filter by words; a filter by sender sends none.
	/// </summary>
	public static ProbeKeywordProblem? Check(IReadOnlyList<string> phrases, bool required)
	{
		if (required && phrases.Count == 0)
		{
			return ProbeKeywordProblem.Required;
		}

		return
			phrases.Count > ConnectedMailbox.MaxProbeKeywords
			|| phrases.Any(phrase => phrase.Length > ConnectedMailbox.MaxProbeKeywordLength)
			? ProbeKeywordProblem.TooLong
			: null;
	}
}
