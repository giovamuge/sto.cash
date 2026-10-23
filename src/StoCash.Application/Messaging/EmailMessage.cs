namespace StoCash.Application.Messaging;

/// <summary>
/// A transport-agnostic inbound message. Produced by any receiver (IMAP
/// today, a webhook later) and consumed by parsing and verification, so
/// neither depends on how the message physically arrived.
/// </summary>
/// <param name="DeliveredTo">
/// The address this message was actually delivered to — in Cloud mode, the
/// per-mailbox ingest address whose owner it therefore belongs to. The
/// envelope, not the content: the <c>From</c> header is a check, never an
/// identifier, because anyone can write one.
///
/// Nullable because a message can arrive without one, and a null recipient
/// must resolve as unattributable rather than fall back to some default.
/// </param>
public sealed record EmailMessage(
	string From,
	string? Subject,
	string Body,
	DateTimeOffset ReceivedAt,
	IReadOnlyList<string> AttachmentTexts,
	string? DeliveredTo = null
)
{
	public EmailMessage(
		string from,
		string? subject,
		string body,
		DateTimeOffset receivedAt,
		string? deliveredTo = null
	)
		: this(from, subject, body, receivedAt, [], deliveredTo) { }
}
