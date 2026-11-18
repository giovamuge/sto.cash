namespace StoCash.Email.Configuration;

/// <summary>
/// The Resend HTTP API as StoCash's outbound mail, in place of SMTP. When
/// <see cref="Enabled"/> it is the one <c>IEmailSender</c>; otherwise SMTP is.
/// The key is a secret: environment variable or .env only, never committed.
/// </summary>
public sealed class ResendSenderOptions
{
	public const string SectionName = "Email:Resend";

	public bool Enabled { get; set; }

	public string ApiKey { get; set; } = "";

	/// <summary>An address on a domain verified in Resend, e.g. "sto.cash &lt;noreply@sto.cash&gt;".</summary>
	public string FromAddress { get; set; } = "";

	public Uri BaseAddress { get; set; } = new("https://api.resend.com/");
}
