namespace StoCash.Application.Messaging;

/// <summary>
/// A raw, transport-specific message before it has been normalized into an
/// <see cref="EmailMessage"/> by an <see cref="Abstractions.IEmailReceiver"/>.
/// </summary>
public sealed record RawEmailInput(
	string From,
	string? Subject,
	string Body,
	DateTimeOffset ReceivedAt
);
