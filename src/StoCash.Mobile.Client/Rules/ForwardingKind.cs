using StoCash.Domain.Notifications;
using StoCash.Mobile.Client.Contracts;

namespace StoCash.Mobile.Client.Rules;

/// <summary>
/// How the owner sets up forwarding, which is a different walk per provider —
/// the same as the web console's lib/mailboxes/forwarding-kind.ts. Outlook is
/// not a filter format: it is stored as Manual and read back from the address,
/// so a resumed setup lands on the same guide.
/// </summary>
public enum ForwardingKind
{
	Gmail,
	Outlook,
	Other,
	Sieve,
}

public static class ForwardingKinds
{
	private static readonly HashSet<string> Gmail = ["gmail.com", "googlemail.com"];

	private static readonly HashSet<string> Outlook =
	[
		"outlook.com",
		"outlook.it",
		"hotmail.com",
		"hotmail.it",
		"live.com",
		"live.it",
		"msn.com",
	];

	/// <summary>
	/// The likeliest kind for an address. Only a guess: a company domain can be
	/// Gmail or Outlook underneath, which is why the owner can change it.
	/// </summary>
	public static ForwardingKind Guess(string address)
	{
		var at = address.LastIndexOf('@');
		var domain = at < 0 ? string.Empty : address[(at + 1)..].Trim().ToLowerInvariant();

		return Gmail.Contains(domain) ? ForwardingKind.Gmail
			: Outlook.Contains(domain) ? ForwardingKind.Outlook
			: ForwardingKind.Other;
	}

	public static FilterFormat FormatOf(ForwardingKind kind) =>
		kind switch
		{
			ForwardingKind.Gmail => FilterFormat.Gmail,
			ForwardingKind.Sieve => FilterFormat.Sieve,
			_ => FilterFormat.Manual,
		};

	/// <summary>The kind a mailbox was set up as, recovered from what the API stored.</summary>
	public static ForwardingKind Of(ConnectedMailboxResponse mailbox) =>
		mailbox.Provider switch
		{
			FilterFormat.Gmail => ForwardingKind.Gmail,
			FilterFormat.Sieve => ForwardingKind.Sieve,
			_ => Guess(mailbox.Address) == ForwardingKind.Outlook
				? ForwardingKind.Outlook
				: ForwardingKind.Other,
		};
}
