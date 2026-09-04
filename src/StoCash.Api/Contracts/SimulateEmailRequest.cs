namespace StoCash.Api.Contracts;

/// <param name="DeliveredTo">
/// Which ingest address to pretend the message arrived on. Optional, and a
/// simulation that omits it exercises the unattributable case on purpose —
/// see <see cref="Application.Messaging.EmailMessage.DeliveredTo"/>.
/// </param>
public sealed record SimulateEmailRequest(
	string From,
	string? Subject,
	string Body,
	DateTimeOffset? ReceivedAt,
	string? DeliveredTo = null
);
