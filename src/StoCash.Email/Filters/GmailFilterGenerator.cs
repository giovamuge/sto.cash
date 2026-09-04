using StoCash.Application.Abstractions;
using StoCash.Application.Messaging;
using StoCash.Domain.Notifications;

namespace StoCash.Email.Filters;

/// <summary>
/// Builds a Gmail-importable filter (Settings → Filters and Blocked Addresses
/// → Import filters). Structure verified against a real, confirmed-working
/// Gmail filter export: an Atom feed with id/updated/author at the feed level,
/// and id/updated/content alongside the criteria/action properties inside
/// &lt;entry&gt; — all required by the Atom spec (RFC 4287), which an earlier
/// version of this generator omitted, breaking Gmail's import.
///
/// The two match conditions (real sender pattern + optional content keywords,
/// or the StoCash verify marker) are combined inside a single "hasTheWord"
/// property using real Gmail search syntax, since separate criteria properties
/// in one entry are ANDed by Gmail, not ORed.
///
/// Gmail only executes the forwardTo action for a destination address the
/// account owner has already verified via Gmail's own native forwarding flow
/// (Settings → Forwarding and POP/IMAP) — this filter alone is not sufficient;
/// that prerequisite must be surfaced to the user separately.
///
/// shouldNeverSpam is emitted alongside forwardTo and is not optional: Gmail
/// does not forward a message it filed as spam, and nothing reports the
/// failure. A bank notification classified as spam would simply never arrive,
/// and so would the verification probe — two silent failures from one cause.
/// </summary>
public sealed class GmailFilterGenerator : IMailFilterGenerator
{
	public FilterFormat Format => FilterFormat.Gmail;

	public string ContentType => "application/xml";

	public string Generate(MailFilterRequest request)
	{
		var query = BuildQuery(request.SenderPattern, request.ContentKeywords);
		var updated = request.UpdatedAt.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ");
		var tagSuffix = request.SourceId.ToString("N");

		return $"""
			<?xml version='1.0' encoding='UTF-8'?>
			<feed xmlns='http://www.w3.org/2005/Atom'
			      xmlns:apps='http://schemas.google.com/apps/2006'>
			  <title>Mail Filters</title>
			  <id>tag:mail.google.com,2008:filters:stocash-{tagSuffix}</id>
			  <updated>{updated}</updated>
			  <author>
			    <name>sto.cash</name>
			    <email>{Escape(request.MailboxAddress)}</email>
			  </author>
			  <entry>
			    <category term='filter'></category>
			    <title>Mail Filter</title>
			    <id>tag:mail.google.com,2008:filter:stocash-{tagSuffix}</id>
			    <updated>{updated}</updated>
			    <content></content>
			    <apps:property name='hasTheWord' value='{Escape(query)}'/>
			    <apps:property name='shouldNeverSpam' value='true'/>
			    <apps:property name='forwardTo' value='{Escape(request.ForwardToAddress)}'/>
			  </entry>
			</feed>
			""";
	}

	/// <summary>
	/// Gmail search syntax, kept as short as valid: {a b c} is the documented
	/// shorthand for (a OR b OR c), and from:@domain needs no parentheses
	/// around a single value. Only multi-word keywords need quoting.
	/// </summary>
	private static string BuildQuery(string senderPattern, IReadOnlyList<string> contentKeywords)
	{
		var fromClause = $"from:{senderPattern}";
		var markerClause = $"subject:\"{FilterMarker.VerifyMarker}\"";

		if (contentKeywords.Count == 0)
		{
			return $"{fromClause} OR {markerClause}";
		}

		var keywordGroup = "{" + string.Join(' ', contentKeywords.Select(QuoteIfMultiWord)) + "}";
		return $"({fromClause} {keywordGroup}) OR {markerClause}";
	}

	private static string QuoteIfMultiWord(string keyword) =>
		keyword.Contains(' ') ? $"\"{keyword}\"" : keyword;

	/// <summary>
	/// Every attribute here is single-quote delimited, so only '&amp;', '&lt;',
	/// '&gt;' and the delimiter itself need escaping — not '"', which the
	/// hasTheWord query uses for phrase quoting. Leaving it raw matches real
	/// Gmail exports (confirmed against a working sample).
	/// </summary>
	private static string Escape(string value) =>
		value
			.Replace("&", "&amp;")
			.Replace("'", "&apos;")
			.Replace("<", "&lt;")
			.Replace(">", "&gt;");
}
