using StoCash.Domain.Mailboxes;

namespace StoCash.Api.Contracts;

/// <param name="Outcome">For a notification, what reconciliation decided.</param>
/// <param name="NotificationSourceId">
/// The source whose sender the message matched; null for a sender the owner
/// has not configured.
/// </param>
/// <param name="Body">
/// Only for a provider message, and only until it expires. Plain text written
/// by whoever sent the message — the <c>From</c> header can be forged — so a
/// client shows it as text and never turns anything in it into a link. The
/// confirmation link a client may offer is the mailbox's own
/// <c>ForwardingConfirmationUrl</c>, which only accepts Google's domains.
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
)
{
	public static InboxEntryResponse FromDomain(InboxEntry entry, DateTimeOffset now) =>
		new(
			entry.Id,
			entry.ConnectedMailboxId,
			entry.From,
			entry.Subject,
			entry.ReceivedAt,
			entry.Kind,
			entry.Outcome,
			entry.PaymentId,
			entry.NotificationSourceId,
			entry.BodyExpiresAt > now ? entry.Body : null
		);
}
