using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;

namespace StoCash.Mobile.Client.Contracts;

public sealed record ConnectedMailboxResponse(
	Guid Id,
	string Address,
	FilterFormat Provider,
	MailboxMethod Method,
	string IngestAddress,
	EmailConnectionState State,
	string? ForwardingConfirmationCode,
	string? ForwardingConfirmationUrl,
	bool ForwardingBlocked,
	DateTimeOffset CreatedAt,
	DateTimeOffset? VerifiedAt
);

public sealed record CreateConnectedMailboxRequest(string Address, FilterFormat Provider);

/// <summary>Sent once; the API stores the password encrypted and never returns it.</summary>
public sealed record ConnectDirectMailboxRequest(
	string Address,
	string Password,
	string? Host = null,
	int? Port = null,
	string? Username = null
);

public sealed record DirectMailboxStatusResponse(
	string Host,
	string Username,
	DateTimeOffset? LastPolledAt,
	string? LastError,
	bool Paused
);

public sealed record MailProviderPresetResponse(string? Host, int? Port, string? AppPasswordHelp);
