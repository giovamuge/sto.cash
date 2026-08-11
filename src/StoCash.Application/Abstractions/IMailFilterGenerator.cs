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
/// </summary>
public readonly record struct MailFilterRequest(
	Guid SourceId,
	string SenderPattern,
	IReadOnlyList<string> ContentKeywords,
	string ForwardToAddress,
	string MailboxAddress,
	DateTimeOffset UpdatedAt
);
