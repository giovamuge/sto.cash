using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;

namespace StoCash.Mobile.Client.Contracts;

public sealed record ConnectedMailboxResponse(
	Guid Id,
	string Address,
	FilterFormat Provider,
	MailboxMethod Method,
	string? IngestAddress,
	EmailConnectionState State,
	string? ForwardingConfirmationCode,
	string? ForwardingConfirmationUrl,
	bool ForwardingBlocked,
	IReadOnlyList<string> ProbeKeywords,
	DateTimeOffset CreatedAt,
	DateTimeOffset? VerifiedAt
);

/// <param name="Keywords">The words the owner's filter looks for; empty means the marker.</param>
public sealed record ProbeKeywordsRequest(IReadOnlyList<string> Keywords);

/// <param name="Body">
/// Only on a provider message, and untrusted: shown as text, never as links.
/// </param>
public sealed record InboxEntryResponse(
	Guid Id,
	Guid ConnectedMailboxId,
	string From,
	string? Subject,
	DateTimeOffset ReceivedAt,
	InboxEntryKind Kind,
	string? Outcome,
	Guid? PaymentId,
	Guid? NotificationSourceId,
	string? Body
);

/// <summary>One page of the unified inbox, and where the next one starts (null on the last).</summary>
public sealed record InboxPage(IReadOnlyList<InboxEntryResponse> Entries, string? Next);

public sealed record CreateConnectedMailboxRequest(string Address, FilterFormat Provider);

/// <param name="ReturnUrl">
/// The console page Google's round trip lands on. From the phone that is
/// <c>/mailboxes/connected</c>: the browser has no console session, and the app
/// picks the new mailbox up by itself when the owner comes back to it.
/// </param>
public sealed record GmailAuthorizeRequest(string? ReturnUrl = null, string? LoginHint = null);

public sealed record GmailAuthorizeResponse(string Url);

public sealed record DirectMailboxStatusResponse(
	string AccountEmail,
	DateTimeOffset? LastPolledAt,
	string? LastError,
	bool Paused
);
