using StoCash.Domain.Mailboxes;

namespace StoCash.Api.Contracts;

/// <param name="Password">
/// An app password, not the account password: Gmail, iCloud and Yahoo issue
/// one per application, and revoking it cuts StoCash off without touching the
/// account. Sent once, stored encrypted, never returned.
/// </param>
/// <param name="Host">Only for providers StoCash does not recognise from the address.</param>
public sealed record ConnectDirectMailboxRequest(
	string Address,
	string Password,
	string? Host = null,
	int? Port = null,
	string? Username = null
);

/// <param name="Paused">Polling stopped after repeated refused logins; reconnect to resume.</param>
public sealed record DirectMailboxStatusResponse(
	string Host,
	string Username,
	DateTimeOffset? LastPolledAt,
	string? LastError,
	bool Paused
)
{
	public static DirectMailboxStatusResponse FromDomain(MailboxCredential credential) =>
		new(
			credential.Host,
			credential.Username,
			credential.LastPolledAt,
			credential.LastError,
			!credential.IsActive
		);
}

/// <param name="Host">Null when the provider is not recognised; the caller must ask.</param>
/// <param name="AppPasswordHelp">Where to create the app password, for that provider.</param>
public sealed record MailProviderPresetResponse(string? Host, int? Port, string? AppPasswordHelp);
