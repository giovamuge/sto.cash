namespace StoCash.Application.Messaging;

/// <summary>
/// A raw, transport-specific message before it has been normalized into an
/// <see cref="EmailMessage"/> by an <see cref="Abstractions.IEmailReceiver"/>.
/// </summary>
/// <param name="DeliveredTo">
/// Which address it arrived on. See <see cref="EmailMessage.DeliveredTo"/> —
/// it carries here too so a pushed or simulated message can be attributed by
/// the same rule as one polled over IMAP.
/// </param>
public sealed record RawEmailInput(
	string From,
	string? Subject,
	string Body,
	DateTimeOffset ReceivedAt,
	string? DeliveredTo = null
);
