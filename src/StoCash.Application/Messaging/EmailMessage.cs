namespace StoCash.Application.Messaging;

/// <summary>
/// A transport-agnostic inbound message. Produced by any receiver (IMAP
/// today, a webhook later) and consumed by parsing and verification, so
/// neither depends on how the message physically arrived.
/// </summary>
public sealed record EmailMessage(
	string From,
	string? Subject,
	string Body,
	DateTimeOffset ReceivedAt,
	IReadOnlyList<string> AttachmentTexts
)
{
	public EmailMessage(string from, string? subject, string body, DateTimeOffset receivedAt)
		: this(from, subject, body, receivedAt, []) { }
}
