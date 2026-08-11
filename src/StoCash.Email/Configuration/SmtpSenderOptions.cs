namespace StoCash.Email.Configuration;

/// <summary>
/// Configuration for the generic SMTP account StoCash uses to send email.
/// Works with Gmail (via an app password) or any other SMTP provider;
/// defaults are pre-filled for Gmail.
/// </summary>
public sealed class SmtpSenderOptions
{
	public const string SectionName = "Email:Smtp";

	public bool Enabled { get; set; }

	public string Host { get; set; } = "smtp.gmail.com";

	public int Port { get; set; } = 587;

	public bool UseSsl { get; set; } = true;

	public string Username { get; set; } = "";

	public string Password { get; set; } = "";

	public string FromAddress { get; set; } = "";
}
