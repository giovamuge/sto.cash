using StoCash.Domain.Mailboxes;
using StoCash.Mobile.Client.Contracts;

namespace StoCash.Mobile.Client.Rules;

/// <summary>What became of a bank notice, in the words the owner needs.</summary>
public enum InboxVerdict
{
	Settled,
	Review,
	NotATransaction,
	Unmatched,
}

public static class InboxVerdictNames
{
	/// <summary>The verdict's name in the message catalogue (<c>inbox.outcome.*</c>), as the console's union spells it.</summary>
	public static string Key(this InboxVerdict verdict) =>
		verdict switch
		{
			InboxVerdict.Settled => "settled",
			InboxVerdict.Review => "review",
			InboxVerdict.NotATransaction => "notATransaction",
			_ => "unmatched",
		};
}

/// <summary>
/// What the owner needs to know about a message in the sto.cash inbox — the
/// console's lib/mailboxes/inbox.ts, tested with the same cases, so the two say
/// the same thing about the same message.
/// </summary>
public static class InboxRules
{
	/// <summary>
	/// What became of a bank notice; null for the other things that reach an
	/// inbox (a provider's message, the forwarding test), which have no outcome.
	/// </summary>
	public static InboxVerdict? VerdictOf(InboxEntryKind kind, string? outcome) =>
		kind != InboxEntryKind.Notification
			? null
			: outcome switch
			{
				"Matched" or "AlreadyPaid" => InboxVerdict.Settled,
				"ReviewRequired" or "Ambiguous" => InboxVerdict.Review,
				"NotATransaction" => InboxVerdict.NotATransaction,
				_ => InboxVerdict.Unmatched,
			};

	/// <summary>
	/// A bank notice from a sender no account's bank writes from. Entries
	/// recorded before the source was tracked carry no id either, so a sender
	/// that still matches one of the banks is not flagged. The patterns are the
	/// senders of the mailbox the message reached.
	/// </summary>
	public static bool IsUnrecognised(
		InboxEntryResponse entry,
		IEnumerable<string> senderPatterns
	) =>
		entry.Kind is InboxEntryKind.Notification or InboxEntryKind.Unreadable
		&& entry.NotificationSourceId is null
		&& !senderPatterns.Any(pattern => SenderMatch.Matches(pattern, entry.From));
}
