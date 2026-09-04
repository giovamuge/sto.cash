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
}
