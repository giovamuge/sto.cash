using MailKit;
using MimeKit;

namespace StoCash.Email.Imap;

/// <summary>
/// Which address a message was delivered to.
///
/// Its own file because it is the attribution primitive: in Cloud mode this is
/// what says whose message just arrived, and everything downstream — which
/// sources are even considered, which account's payments may be settled —
/// rests on it. The From header is a check; this is the identifier.
/// </summary>
public sealed partial class ImapMessageReader
{
	/// <summary>
	/// Which address this message was delivered to, in the order the answer
	/// gets less trustworthy.
	///
	/// <c>Delivered-To</c> first: the receiving MTA prepends it, so on a
	/// forwarded message the topmost one is the address on our own catch-all,
	/// not the customer's own inbox further down the chain. MimeKit's header
	/// indexer returns the first occurrence in document order, which is
	/// exactly that one. <c>X-Original-To</c> is the Postfix-family
	/// equivalent for servers that do not write the first.
	///
	/// The envelope To is last and weakest: on a forward it is whatever the
	/// original message said, so it names the customer's own address rather
	/// than the ingest address. It is kept because a message reaching this
	/// mailbox directly — not forwarded — has nothing else, and null here
	/// means unattributable rather than trusted.
	/// </summary>
	public static string? ResolveRecipient(MimeMessage mime) =>
		ParseAddress(mime.Headers["Delivered-To"])
		?? ParseAddress(mime.Headers["X-Original-To"])
		?? mime.To.Mailboxes.FirstOrDefault()?.Address;

	/// <summary>
	/// The same rule against a fetched summary, so the cheap envelope pass can
	/// scope itself without downloading the message first. The receiver asks
	/// for exactly these two headers alongside the envelope.
	/// </summary>
	public static string? ResolveRecipient(IMessageSummary summary) =>
		ParseAddress(summary.Headers?["Delivered-To"])
		?? ParseAddress(summary.Headers?["X-Original-To"])
		?? summary.Envelope?.To.Mailboxes.FirstOrDefault()?.Address;

	private static string? ParseAddress(string? headerValue)
	{
		if (string.IsNullOrWhiteSpace(headerValue))
		{
			return null;
		}

		// The header may be a bare address or an angle-addr; both are common,
		// and a value that is neither is not something to attribute on.
		return MailboxAddress.TryParse(headerValue, out var mailbox) ? mailbox.Address : null;
	}
}
