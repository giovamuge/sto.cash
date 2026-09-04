using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;

namespace StoCash.Api.Contracts;

/// <param name="IngestAddress">
/// Where this mailbox's filter must forward to. Derived from the mailbox id,
/// unique to it, and the only thing that says whose message just arrived — so
/// it is returned on every read rather than shown once.
/// </param>
public sealed record ConnectedMailboxResponse(
	Guid Id,
	string Address,
	FilterFormat Provider,
	string IngestAddress,
	EmailConnectionState State,
	DateTimeOffset CreatedAt,
	DateTimeOffset? VerifiedAt
)
{
	public static ConnectedMailboxResponse FromDomain(ConnectedMailbox mailbox, string domain) =>
		new(
			mailbox.Id,
			mailbox.Address,
			mailbox.Provider,
			mailbox.IngestAddressOn(domain),
			mailbox.State,
			mailbox.CreatedAt,
			mailbox.VerifiedAt
		);
}
