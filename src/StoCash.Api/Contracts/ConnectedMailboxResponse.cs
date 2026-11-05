using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;

namespace StoCash.Api.Contracts;

/// <param name="IngestAddress">
/// Where this mailbox's filter must forward to. Derived from the mailbox id,
/// unique to it, and the only thing that says whose message just arrived — so
/// it is returned on every read rather than shown once. Null for a direct
/// (Gmail API) connection, which forwards nothing and has no address to use.
/// </param>
/// <param name="ForwardingConfirmationCode">
/// The code Google mailed to that address, once it has arrived. Gmail will not
/// forward anything to a destination until this is pasted back into its
/// forwarding settings, so showing it is the step that unblocks onboarding.
/// </param>
/// <param name="ForwardingBlocked">
/// The confirmation has not arrived in far longer than Google takes. Usually a
/// Workspace tenant that forbids external forwarding, where nothing ever fails
/// visibly and the mailbox would otherwise stay Pending for ever.
/// </param>
/// <param name="ProbeKeywords">
/// The words the owner declared their filter looks for, which every probe
/// carries. The probe's code itself is never returned.
/// </param>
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
)
{
	public static ConnectedMailboxResponse FromDomain(
		ConnectedMailbox mailbox,
		string domain,
		DateTimeOffset now,
		TimeSpan confirmationTimeout
	) =>
		new(
			mailbox.Id,
			mailbox.Address,
			mailbox.Provider,
			mailbox.Method,
			mailbox.Method == MailboxMethod.Forwarding ? mailbox.IngestAddressOn(domain) : null,
			mailbox.State,
			mailbox.ForwardingConfirmationCode,
			mailbox.ForwardingConfirmationUrl,
			mailbox.IsForwardingConfirmationOverdue(now, confirmationTimeout),
			mailbox.ProbeKeywords,
			mailbox.CreatedAt,
			mailbox.VerifiedAt
		);
}
