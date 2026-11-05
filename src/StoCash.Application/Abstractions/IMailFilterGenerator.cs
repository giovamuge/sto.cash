using StoCash.Domain.Notifications;

namespace StoCash.Application.Abstractions;

/// <summary>
/// Strategy port for producing the mailbox-side forwarding rule a user must
/// install so their provider's notifications reach StoCash. One
/// implementation per <see cref="FilterFormat"/>; the format is data on the
/// NotificationSource, so the API resolves a generator instead of switching
/// on the enum at the call site.
/// </summary>
public interface IMailFilterGenerator
{
	FilterFormat Format { get; }

	/// <summary>MIME type the generated payload should be served as.</summary>
	string ContentType { get; }

	string Generate(MailFilterRequest request);
}

/// <summary>
/// Everything a generator needs, passed by value: a struct so resolving and
/// generating a filter costs no extra heap allocation.
///
/// Several senders make one rule, ORed together with the verification marker:
/// a mailbox connected with three banks imports one filter, not three, and the
/// probe that comes back through it proves the rule all three share.
/// </summary>
/// <param name="FilterId">The source or mailbox the filter is for; tags it in Gmail.</param>
public readonly record struct MailFilterRequest(
	Guid FilterId,
	IReadOnlyList<MailFilterSender> Senders,
	string ForwardToAddress,
	string MailboxAddress,
	DateTimeOffset UpdatedAt
)
{
	/// <summary>A filter for one bank.</summary>
	public MailFilterRequest(
		Guid filterId,
		string senderPattern,
		IReadOnlyList<string> contentKeywords,
		string forwardToAddress,
		string mailboxAddress,
		DateTimeOffset updatedAt
	)
		: this(
			filterId,
			[new MailFilterSender(senderPattern, contentKeywords)],
			forwardToAddress,
			mailboxAddress,
			updatedAt
		) { }
}

/// <summary>One bank's half of a filter: its sender, narrowed by any of its words.</summary>
public readonly record struct MailFilterSender(
	string SenderPattern,
	IReadOnlyList<string> ContentKeywords
);
