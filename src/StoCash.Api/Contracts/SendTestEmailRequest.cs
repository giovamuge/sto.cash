namespace StoCash.Api.Contracts;

public sealed record SendTestEmailRequest(string To, string Subject, string Body);
