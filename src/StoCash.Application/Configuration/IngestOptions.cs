namespace StoCash.Application.Configuration;

/// <summary>
/// The catch-all that receives forwarded notifications, and the key the
/// per-mailbox addresses on it are derived from.
///
/// Only <see cref="DeploymentMode.Cloud"/> needs these. In SelfHosted mode the
/// operator owns the ingestion mailbox outright, so there is no untrusted
/// forwarding hop to attribute and no address to derive.
/// </summary>
public sealed class IngestOptions
{
	public const string SectionName = "Ingest";

	/// <summary>
	/// The subdomain holding the MX, e.g. <c>in.sto.cash</c>. It receives and
	/// never sends; the sending domain is kept separate so the two carry
	/// independent reputations.
	/// </summary>
	public string Domain { get; set; } = string.Empty;

	/// <summary>
	/// HMAC key every ingest address is derived from. Rotating it retires every
	/// address issued under the previous version at once — they stay
	/// recognisable as StoCash's, and their owners can be told to redo the
	/// setup. Bump <c>IngestAddress.CurrentVersion</c> in the same change.
	/// </summary>
	public string ServerKey { get; set; } = string.Empty;

	/// <summary>
	/// Shared with the inbound relay (the Cloudflare Email Worker in
	/// deploy/cloudflare) that pushes each message to <c>POST /inbound/email</c>
	/// with an HMAC over the envelope recipient and the raw message. Empty
	/// disables that route, leaving IMAP as the only way in.
	///
	/// Separate from <see cref="ServerKey"/> on purpose: one derives addresses
	/// and rotating it retires them all; this only authenticates a hop, and
	/// rotating it costs nothing but a redeploy of the relay.
	/// </summary>
	public string RelaySecret { get; set; } = string.Empty;

	/// <summary>
	/// How long a mailbox may sit waiting for Google's forwarding confirmation
	/// before StoCash says something is probably wrong rather than merely slow.
	///
	/// The case worth naming is a Workspace tenant that blocks external
	/// forwarding: the confirmation is never delivered, nothing reports a
	/// failure, and without this the mailbox stays Pending for ever with no
	/// explanation. Google normally sends within a minute or two.
	/// </summary>
	public TimeSpan ForwardingConfirmationTimeout { get; set; } = TimeSpan.FromHours(1);

	/// <summary>
	/// How long an entry stays in the owner's sto.cash inbox. Long enough to
	/// answer "did that notification arrive?" about last week's transfer.
	/// </summary>
	public TimeSpan InboxRetention { get; set; } = TimeSpan.FromDays(30);

	/// <summary>
	/// How long a provider message (Google's forwarding confirmation) keeps its
	/// body. It is only needed while the owner finishes the setup.
	/// </summary>
	public TimeSpan InboxBodyRetention { get; set; } = TimeSpan.FromDays(7);
}
