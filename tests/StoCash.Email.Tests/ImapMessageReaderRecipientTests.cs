using MimeKit;
using StoCash.Email.Imap;

namespace StoCash.Email.Tests;

/// <summary>
/// Which address a message says it was delivered to. In Cloud mode this is
/// what attributes it to an account, so the order the headers are consulted in
/// is a security property, not a preference.
/// </summary>
public class ImapMessageReaderRecipientTests
{
	private static MimeMessage Message(params (string Name, string Value)[] headers)
	{
		var message = new MimeMessage
		{
			Subject = "Bonifico ricevuto",
			Body = new TextPart("plain") { Text = "Importo: 42,00 EUR" },
		};

		message.From.Add(new MailboxAddress("Banca", "noreply@bank.example"));

		foreach (var (name, value) in headers)
		{
			message.Headers.Add(name, value);
		}

		return message;
	}

	[Fact]
	public void DeliveredTo_IsPreferred()
	{
		var message = Message(
			("Delivered-To", "v01abcdefghijklm@in.sto.cash"),
			("X-Original-To", "someone-else@in.sto.cash")
		);
		message.To.Add(new MailboxAddress("Anna", "anna@gmail.com"));

		Assert.Equal("v01abcdefghijklm@in.sto.cash", ImapMessageReader.ResolveRecipient(message));
	}

	/// <summary>
	/// The receiving MTA prepends its own Delivered-To, so on a forwarded
	/// message the topmost one is the address on StoCash's catch-all and the
	/// ones below it belong to hops earlier in the chain. Taking a later one
	/// would attribute the message to whatever the customer's own inbox is
	/// called, which is not an ingest address at all.
	/// </summary>
	[Fact]
	public void TheFirstDeliveredTo_Wins()
	{
		var message = Message(
			("Delivered-To", "v01abcdefghijklm@in.sto.cash"),
			("Delivered-To", "anna@gmail.com")
		);

		Assert.Equal("v01abcdefghijklm@in.sto.cash", ImapMessageReader.ResolveRecipient(message));
	}

	[Fact]
	public void XOriginalTo_IsUsedWhenDeliveredToIsAbsent()
	{
		var message = Message(("X-Original-To", "<v01abcdefghijklm@in.sto.cash>"));
		message.To.Add(new MailboxAddress("Anna", "anna@gmail.com"));

		Assert.Equal("v01abcdefghijklm@in.sto.cash", ImapMessageReader.ResolveRecipient(message));
	}

	[Fact]
	public void TheEnvelopeTo_IsTheLastResort()
	{
		var message = Message();
		message.To.Add(new MailboxAddress("Anna", "anna@gmail.com"));

		Assert.Equal("anna@gmail.com", ImapMessageReader.ResolveRecipient(message));
	}

	/// <summary>
	/// Null, not a guess: a message with no recipient at all must resolve as
	/// unattributable rather than fall through to some default account.
	/// </summary>
	[Fact]
	public void AMessageWithNoRecipient_ResolvesToNull() =>
		Assert.Null(ImapMessageReader.ResolveRecipient(Message()));

	[Fact]
	public void AnUnparseableHeader_FallsThroughRatherThanBeingTrusted()
	{
		var message = Message(("Delivered-To", "not an address"));
		message.To.Add(new MailboxAddress("Anna", "anna@gmail.com"));

		Assert.Equal("anna@gmail.com", ImapMessageReader.ResolveRecipient(message));
	}
}
