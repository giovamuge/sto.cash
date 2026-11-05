using System.Text;

namespace StoCash.Domain.Tests;

/// <summary>
/// Google's forwarding confirmation, and the case where it never comes.
///
/// Gmail will not forward to a destination until the request it mails there
/// has been confirmed, by its link or, in the older format, its code. With one
/// shared ingest address that request was unattributable, which is why this
/// onboarding step could not complete at all; per mailbox, it can be shown to
/// the right person.
/// </summary>
public class ConnectedMailboxForwardingTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static readonly byte[] Key = Encoding.UTF8.GetBytes("a-server-key");

	private static ConnectedMailbox CreateMailbox() =>
		ConnectedMailbox.Create(Guid.NewGuid(), "user@gmail.com", FilterFormat.Gmail, Key, Now);

	[Fact]
	public void RecordsTheCodeAndTheLink()
	{
		var mailbox = CreateMailbox();

		Assert.True(
			mailbox.TryRecordForwardingConfirmation(
				"123456789",
				"https://mail-settings.google.com/mail/vf-abc",
				Now
			)
		);

		Assert.Equal("123456789", mailbox.ForwardingConfirmationCode);
		Assert.Equal(
			"https://mail-settings.google.com/mail/vf-abc",
			mailbox.ForwardingConfirmationUrl
		);
		Assert.Equal(Now, mailbox.ForwardingConfirmationAt);
	}

	/// <summary>
	/// A resend carries the same code, and a later message must not replace
	/// the one the user is mid-way through pasting.
	/// </summary>
	[Fact]
	public void DoesNotReplaceACodeAlreadyRecorded()
	{
		var mailbox = CreateMailbox();
		mailbox.TryRecordForwardingConfirmation("123456789", null, Now);

		Assert.False(mailbox.TryRecordForwardingConfirmation("987654321", null, Now.AddHours(1)));
		Assert.Equal("123456789", mailbox.ForwardingConfirmationCode);
	}

	/// <summary>
	/// Google's current message: a link and no code anywhere. Requiring the
	/// code absorbed a real confirmation and showed it to nobody.
	/// </summary>
	[Fact]
	public void RecordsALinkThatCameWithoutACode()
	{
		var mailbox = CreateMailbox();

		Assert.True(
			mailbox.TryRecordForwardingConfirmation(
				null,
				"https://mail-settings.google.com/mail/vf-abc",
				Now
			)
		);

		Assert.Null(mailbox.ForwardingConfirmationCode);
		Assert.Equal(
			"https://mail-settings.google.com/mail/vf-abc",
			mailbox.ForwardingConfirmationUrl
		);
		Assert.False(
			mailbox.IsForwardingConfirmationOverdue(Now.AddHours(2), TimeSpan.FromHours(1))
		);
	}

	[Fact]
	public void DoesNotReplaceALinkAlreadyRecorded()
	{
		var mailbox = CreateMailbox();
		mailbox.TryRecordForwardingConfirmation(null, "https://mail-settings.google.com/a", Now);

		Assert.False(
			mailbox.TryRecordForwardingConfirmation(
				null,
				"https://mail-settings.google.com/b",
				Now.AddHours(1)
			)
		);
		Assert.Equal("https://mail-settings.google.com/a", mailbox.ForwardingConfirmationUrl);
	}

	[Theory]
	[InlineData("", null)]
	[InlineData("   ", "  ")]
	[InlineData(null, null)]
	public void IgnoresAConfirmationWithNeitherCodeNorLink(string? code, string? url) =>
		Assert.False(CreateMailbox().TryRecordForwardingConfirmation(code, url, Now));

	[Fact]
	public void AFreshMailboxIsNotYetOverdue() =>
		Assert.False(CreateMailbox().IsForwardingConfirmationOverdue(Now, TimeSpan.FromHours(1)));

	/// <summary>
	/// The case this exists for: a Workspace tenant that forbids external
	/// forwarding. Nothing fails visibly, so without a deadline the mailbox
	/// stays Pending for ever with no explanation.
	/// </summary>
	[Fact]
	public void BecomesOverdueWhenTheConfirmationNeverArrives() =>
		Assert.True(
			CreateMailbox().IsForwardingConfirmationOverdue(Now.AddHours(2), TimeSpan.FromHours(1))
		);

	[Fact]
	public void IsNotOverdueOnceTheConfirmationArrives()
	{
		var mailbox = CreateMailbox();
		mailbox.TryRecordForwardingConfirmation("123456789", null, Now);

		Assert.False(
			mailbox.IsForwardingConfirmationOverdue(Now.AddHours(2), TimeSpan.FromHours(1))
		);
	}

	/// <summary>A mailbox already proven is not waiting for anything.</summary>
	[Fact]
	public void IsNotOverdueOnceConnected()
	{
		var mailbox = CreateMailbox();
		mailbox.MarkConnected(Now);

		Assert.False(
			mailbox.IsForwardingConfirmationOverdue(Now.AddHours(2), TimeSpan.FromHours(1))
		);
	}
}
