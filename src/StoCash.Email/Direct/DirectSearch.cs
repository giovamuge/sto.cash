using MailKit.Search;
using StoCash.Domain.Notifications;

namespace StoCash.Email.Direct;

/// <summary>
/// What to ask someone's own inbox for: mail from one of their banks that also
/// contains one of that bank's words — "bonifico", "accredito". Evaluated by
/// their mail server, so the thousands of unrelated messages in a personal
/// inbox are never listed, let alone downloaded; StoCash sees the handful that
/// look like a payment and nothing else.
///
/// Per source, sender AND any of its keywords — the same rule the generated
/// Gmail filter applies — with the sources OR'd together.
/// </summary>
public static class DirectSearch
{
	/// <summary>Null when the account has no source yet: then nothing is worth reading.</summary>
	public static SearchQuery? For(IReadOnlyList<NotificationSource> sources)
	{
		SearchQuery? query = null;

		foreach (var source in sources)
		{
			var sender = source.SenderPattern.Trim();
			if (sender.Length == 0)
			{
				continue;
			}

			SearchQuery term = SearchQuery.FromContains(sender);

			SearchQuery? words = null;
			foreach (var keyword in source.ContentKeywords)
			{
				var body = SearchQuery.BodyContains(keyword);
				words = words is null ? body : words.Or(body);
			}

			if (words is not null)
			{
				term = term.And(words);
			}

			query = query is null ? term : query.Or(term);
		}

		return query;
	}
}
