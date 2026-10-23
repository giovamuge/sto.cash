using StoCash.Domain.Notifications;

namespace StoCash.Domain.Mailboxes;

/// <summary>
/// One mailbox a customer has connected: their own address, the provider whose
/// filter format they need, and the ingest address StoCash derived for it.
///
/// The mailbox, not the notification source, is the unit that owns an ingest
/// address. Gmail makes that the right default: every forwarding destination
/// costs a full Google verification round trip, so one address per source would
/// charge a user three verifications for three banks. The address only has to
/// answer <em>whose message is this</em>; which bank it is gets resolved
/// afterwards, among that user's own sources.
///
/// Verification state and the transitions live in
/// <c>ConnectedMailbox.Verification.cs</c>; this file is the state and how it
/// is created.
/// </summary>
public sealed partial class ConnectedMailbox
{
	public Guid Id { get; private set; }

	public Guid OwnerUserId { get; private set; }

	/// <summary>
	/// The customer's own mailbox address — where their filter forwards
	/// <em>from</em>. StoCash never connects to it; it is here so the owner can
	/// tell their connected mailboxes apart, and so the forwarding
	/// confirmation can be shown to the right person.
	/// </summary>
	public string Address { get; private set; } = string.Empty;

	public FilterFormat Provider { get; private set; }

	/// <summary>
	/// The local part of the derived ingest address, stored and indexed because
	/// an HMAC cannot be inverted: the inbound direction is a lookup, not a
	/// computation. Empty only in the window between the migration that created
	/// this row and the backfill that derives it — see
	/// <see cref="TryDeriveIngestLocalPart"/>.
	/// </summary>
	public string IngestLocalPart { get; private set; } = string.Empty;

	public EmailConnectionState State { get; private set; }

	public DateTimeOffset CreatedAt { get; private set; }

	public DateTimeOffset? VerifiedAt { get; private set; }

	/// <summary>
	/// The code Google mails to a forwarding destination before it will
	/// forward anything to it, intercepted on the way in. Null until it
	/// arrives — see <c>ConnectedMailbox.Verification.cs</c>.
	/// </summary>
	public string? ForwardingConfirmationCode { get; private set; }

	/// <summary>The one-click confirmation link from the same message.</summary>
	public string? ForwardingConfirmationUrl { get; private set; }

	public DateTimeOffset? ForwardingConfirmationAt { get; private set; }

	private ConnectedMailbox() { }

	public static ConnectedMailbox Create(
		Guid ownerUserId,
		string address,
		FilterFormat provider,
		ReadOnlySpan<byte> serverKey,
		DateTimeOffset now
	)
	{
		if (ownerUserId == Guid.Empty)
		{
			throw new ArgumentException("An owner is required.", nameof(ownerUserId));
		}

		if (string.IsNullOrWhiteSpace(address))
		{
			throw new ArgumentException("A mailbox address is required.", nameof(address));
		}

		// The id is minted and the local part derived from it in the same
		// place, so the two can never disagree about which address belongs to
		// which mailbox.
		var id = Guid.NewGuid();

		return new ConnectedMailbox
		{
			Id = id,
			OwnerUserId = ownerUserId,
			Address = address.Trim(),
			Provider = provider,
			IngestLocalPart = IngestAddress.LocalPartFor(id, serverKey),
			State = EmailConnectionState.Pending,
			CreatedAt = now,
		};
	}

	/// <summary>
	/// The full address the customer's filter forwards to, on the configured
	/// ingest domain. The domain is deployment configuration rather than state,
	/// so it is passed in instead of stored on every row.
	/// </summary>
	public string IngestAddressOn(string domain) => $"{IngestLocalPart}@{domain}";
}
