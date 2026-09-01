namespace StoCash.Api.Contracts;

/// <param name="LastIngestedAt">
/// When the mailbox checkpoint last advanced — that is, when a message was
/// last actually processed. Null when no mailbox has been polled yet, which is
/// the normal state before IMAP is configured.
/// </param>
public sealed record IngestionStatusResponse(DateTimeOffset? LastIngestedAt);
