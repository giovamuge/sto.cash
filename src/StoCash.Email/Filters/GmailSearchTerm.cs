namespace StoCash.Email.Filters;

/// <summary>
/// One bank in Gmail search syntax: its sender, and — when it has any — one of
/// its words. The same condition serves the importable filter (as its
/// hasTheWord query) and the direct connection (as the Gmail API's <c>q</c>),
/// so what a forwarding filter sends and what a direct read asks for can never
/// disagree.
///
/// Kept as short as valid: {a b c} is the documented shorthand for
/// (a OR b OR c), and from:@domain needs no parentheses around a single value.
/// Only multi-word keywords need quoting.
/// </summary>
public static class GmailSearchTerm
{
	public static string For(string senderPattern, IReadOnlyList<string> contentKeywords)
	{
		var fromClause = $"from:{senderPattern.Trim()}";
		if (contentKeywords.Count == 0)
		{
			return fromClause;
		}

		var keywords = "{" + string.Join(' ', contentKeywords.Select(QuoteIfMultiWord)) + "}";
		return $"({fromClause} {keywords})";
	}

	private static string QuoteIfMultiWord(string keyword) =>
		keyword.Contains(' ') ? $"\"{keyword}\"" : keyword;
}
