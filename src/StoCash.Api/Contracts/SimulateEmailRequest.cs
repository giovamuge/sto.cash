namespace StoCash.Api.Contracts;

public sealed record SimulateEmailRequest(
	string From,
	string? Subject,
	string Body,
	DateTimeOffset? ReceivedAt
);
