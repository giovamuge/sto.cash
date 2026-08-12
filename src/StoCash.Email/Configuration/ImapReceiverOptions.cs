namespace StoCash.Email.Configuration;

/// <summary>
/// Configuration for the generic IMAP mailbox StoCash polls for forwarded
/// payment notifications. Works with Gmail (via an app password) or any other
/// IMAP provider; defaults are pre-filled for Gmail.
/// </summary>
public sealed class ImapReceiverOptions
{
	public const string SectionName = "Email:Imap";

	public bool Enabled { get; set; }

	public string Host { get; set; } = "imap.gmail.com";

	public int Port { get; set; } = 993;

	public bool UseSsl { get; set; } = true;

	public string Username { get; set; } = "";

	public string Password { get; set; } = "";

	public string Folder { get; set; } = "INBOX";

	/// <summary>
	/// Upper bound on a single ingestion run (connect + search + fetch).
	/// Guards against a stalled IMAP connection (e.g. server-side throttling)
	/// holding the worker process open indefinitely — the run is abandoned and
	/// logged instead, and the next scheduled run resumes from the same
	/// checkpoint.
	///
	/// How often a run happens is deliberately not configured here: that is
	/// the systemd timer's job (see deploy/), so the schedule can change
	/// without rebuilding the application.
	/// </summary>
	public TimeSpan CycleTimeout { get; set; } = TimeSpan.FromMinutes(2);
}
