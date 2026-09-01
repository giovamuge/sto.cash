namespace StoCash.Email.Parsing.Text;

/// <summary>
/// The text immediately around a candidate, and nothing else.
///
/// Three bounds apply at once and the tightest wins: a character budget, the
/// nearest sentence or line break, and the neighbouring candidate. The last is
/// what makes "commissione di EUR 2 sul bonifico di EUR 50" readable — each
/// amount gets only the words between it and the previous one, so neither
/// number can borrow the other's qualifier.
/// </summary>
internal static class TextWindows
{
	private const string Boundaries = ".!?;\n\r";

	public static string Left(string text, int start, int floor, int budget)
	{
		var lower = Math.Max(floor, start - budget);
		for (var index = start - 1; index >= lower; index--)
		{
			if (Boundaries.Contains(text[index], StringComparison.Ordinal))
			{
				lower = index + 1;
				break;
			}
		}

		return lower >= start ? string.Empty : text[lower..start];
	}

	public static string Right(string text, int end, int ceiling, int budget)
	{
		var upper = Math.Min(ceiling, Math.Min(text.Length, end + budget));
		for (var index = end; index < upper; index++)
		{
			if (Boundaries.Contains(text[index], StringComparison.Ordinal))
			{
				upper = index;
				break;
			}
		}

		return upper <= end ? string.Empty : text[end..upper];
	}

	/// <summary>
	/// Splits into the units the intent classifier scores independently. One
	/// informative sentence in a page of boilerplate is the normal shape of a
	/// bank notification, so the message is judged by its best line rather than
	/// by an average that the boilerplate would dominate.
	/// </summary>
	public static List<string> Sentences(string text)
	{
		var sentences = new List<string>();
		var start = 0;
		for (var index = 0; index <= text.Length; index++)
		{
			var atEnd = index == text.Length;
			if (!atEnd && !Boundaries.Contains(text[index], StringComparison.Ordinal))
			{
				continue;
			}

			var sentence = text[start..index].Trim();
			if (sentence.Length > 1)
			{
				sentences.Add(sentence);
			}

			start = index + 1;
		}

		return sentences;
	}
}
