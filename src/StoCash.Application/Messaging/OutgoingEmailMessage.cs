namespace StoCash.Application.Messaging;

public sealed record OutgoingEmailMessage(string To, string Subject, string Body);
