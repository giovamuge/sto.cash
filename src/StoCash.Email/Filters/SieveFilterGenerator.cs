using StoCash.Application.Abstractions;
using StoCash.Application.Messaging;
using StoCash.Domain.Notifications;

namespace StoCash.Email.Filters;

/// <summary>
/// Builds a Sieve script (RFC 5228, :copy from RFC 3894, body matching from
/// RFC 5173) that a Sieve-capable mail server accepts directly — e.g.
/// self-hosted Dovecot+ManageSieve, or a provider that accepts raw Sieve
/// uploads. An open standard, unlike Gmail's proprietary filter XML, and needs
/// no OAuth.
///
/// Same OR logic as <see cref="GmailFilterGenerator"/>: match the real sender
/// pattern (optionally narrowed to messages whose body also contains any of
/// the given keywords) or the StoCash verify marker, redirect a copy to the
/// ingestion address.
/// </summary>
public sealed class SieveFilterGenerator : IMailFilterGenerator
{
	public FilterFormat Format => FilterFormat.Sieve;

	public string ContentType => "text/plain";

	public string Generate(MailFilterRequest request)
	{
		var requireExtensions = request.Senders.Any(sender => sender.ContentKeywords.Count > 0)
			? "\"copy\", \"body\""
			: "\"copy\"";
		var senderConditions = string.Join(
			",\n    ",
			request.Senders.Select(sender =>
				BuildSenderCondition(sender.SenderPattern, sender.ContentKeywords)
			)
		);

		return $$"""
			require [{{requireExtensions}}];

			if anyof (
			    {{senderConditions}},
			    header :contains "subject" "{{Escape(FilterMarker.VerifyMarker)}}"
			) {
			    redirect :copy "{{Escape(request.ForwardToAddress)}}";
			}
			""";
	}

	private static string BuildSenderCondition(
		string senderPattern,
		IReadOnlyList<string> contentKeywords
	)
	{
		var fromCheck = $"address :contains \"from\" \"{Escape(senderPattern)}\"";

		if (contentKeywords.Count == 0)
		{
			return fromCheck;
		}

		var keywordChecks = string.Join(
			",\n            ",
			contentKeywords.Select(k => $"body :contains \"{Escape(k)}\"")
		);

		return $$"""
			allof(
			    {{fromCheck}},
			    anyof(
			            {{keywordChecks}}
			    )
			)
			""";
	}

	private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
