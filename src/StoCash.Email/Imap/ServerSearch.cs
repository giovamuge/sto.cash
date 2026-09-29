using MailKit.Search;
using StoCash.Application.Mailboxes;
using StoCash.Application.Messaging;
using StoCash.Domain.Notifications;

namespace StoCash.Email.Imap;

/// <summary>
/// The part of "is this message for us?" the mail server can answer itself, so
/// unrelated mail is never even listed, let alone downloaded. A busy mailbox
/// then costs the VPS what its bank notifications cost, not what its traffic
/// costs.
///
/// The server's answer only narrows. Everything it returns is still checked
/// here — recipient, anchored sender match — because IMAP's FROM is a plain
/// substring search and the envelope check is the one that is exact.
/// </summary>
public static class ServerSearch
{
	/// <summary>
	/// Beyond this many senders the OR tree stops being cheap for the server
	/// to evaluate, and the envelope pass alone is the better deal.
	/// </summary>
	private const int MaxSenders = 40;

	/// <summary>Null when narrowing on the server would not pay off.</summary>
	public static SearchQuery? ForSenders(IReadOnlyList<NotificationSource> sources)
	{
		var senders = sources
			.Select(source => source.SenderPattern.Trim())
			.Where(pattern => pattern.Length > 0)
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.ToList();

		if (senders.Count > MaxSenders)
		{
			return null;
		}

		// Google's confirmation and the probe must always get through.
		SearchQuery query = SearchQuery
			.SubjectContains(FilterMarker.VerifyMarker)
			.Or(SearchQuery.FromContains(ForwardingConfirmationService.Sender));

		foreach (var sender in senders)
		{
			query = query.Or(SearchQuery.FromContains(sender));
		}

		return query;
	}
}
