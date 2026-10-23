using System.Text;

namespace StoCash.Domain.Tests;

/// <summary>
/// Google's forwarding confirmation, and the case where it never comes.
///
/// Gmail will not forward to a destination until the code it mails there has
/// been pasted back into its settings. With one shared ingest address that
/// code was unattributable, which is why this onboarding step could not
/// complete at all; per mailbox, it can be shown to the right person.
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

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	public void IgnoresABlankCode(string code) =>
		Assert.False(CreateMailbox().TryRecordForwardingConfirmation(code, null, Now));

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
