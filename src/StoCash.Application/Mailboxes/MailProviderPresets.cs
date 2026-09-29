namespace StoCash.Application.Mailboxes;

/// <summary>
/// The IMAP server behind the address people actually have, so the only thing
/// they type is the app password. Unknown domains fall back to asking for the
/// host, which is the honest answer rather than a guess.
///
/// Outlook and Hotmail are absent on purpose: Microsoft no longer accepts
/// passwords over IMAP for them, only OAuth, so offering a direct connection
/// would be a promise that fails at the login. Those users forward instead.
/// </summary>
public static class MailProviderPresets
{
	public sealed record Preset(string Host, int Port, string AppPasswordHelp);

	private static readonly Dictionary<string, Preset> ByDomain = new(
		StringComparer.OrdinalIgnoreCase
	)
	{
		["gmail.com"] = Gmail,
		["googlemail.com"] = Gmail,
		["icloud.com"] = new("imap.mail.me.com", 993, "https://support.apple.com/102654"),
		["me.com"] = new("imap.mail.me.com", 993, "https://support.apple.com/102654"),
		["yahoo.com"] = new("imap.mail.yahoo.com", 993, "https://help.yahoo.com/kb/SLN15241.html"),
		["yahoo.it"] = new("imap.mail.yahoo.com", 993, "https://help.yahoo.com/kb/SLN15241.html"),
		["libero.it"] = new("imapmail.libero.it", 993, "https://aiuto.libero.it/"),
		["virgilio.it"] = new("in.virgilio.it", 993, "https://aiuto.virgilio.it/"),
	};

	private static Preset Gmail =>
		new("imap.gmail.com", 993, "https://myaccount.google.com/apppasswords");

	public static Preset? For(string address)
	{
		var at = address.LastIndexOf('@');
		return at < 0 ? null : ByDomain.GetValueOrDefault(address[(at + 1)..].Trim());
	}
}
