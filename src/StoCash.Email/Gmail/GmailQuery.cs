using System.Globalization;
using StoCash.Domain.Notifications;
using StoCash.Email.Filters;

namespace StoCash.Email.Gmail;

/// <summary>
/// What to ask someone's own Gmail for: mail from one of their banks that also
/// contains one of that bank's words — "bonifico", "accredito" — received after
/// the boundary. Google evaluates it, so the thousands of unrelated messages in
/// a personal inbox are never listed, let alone downloaded; StoCash sees the
/// handful that look like a payment and nothing else.
///
/// Per bank, the same term the forwarding filter uses (<see cref="GmailSearchTerm"/>),
/// the banks OR'd together.
/// </summary>
public static class GmailQuery
{
	/// <summary>Null when the account has no bank yet: then nothing is worth reading.</summary>
	public static string? For(IReadOnlyList<NotificationSource> sources, long watchFromMilliseconds)
	{
		var terms = new List<string>(sources.Count);
		foreach (var source in sources)
		{
			if (source.SenderPattern.Trim().Length > 0)
			{
				terms.Add(GmailSearchTerm.For(source.SenderPattern, source.ContentKeywords));
			}
		}

		if (terms.Count == 0)
		{
			return null;
		}

		// after: takes Unix seconds and is inclusive of that second; the
		// receiver drops anything not strictly newer than the boundary.
		var after = (watchFromMilliseconds / 1000).ToString(CultureInfo.InvariantCulture);
		return $"({string.Join(" OR ", terms)}) after:{after}";
	}
}
