namespace StoCash.Domain.Tests;

/// <summary>
/// The forwarding test belongs to the mailbox: its code, and the words the
/// owner's hand-written filter looks for.
/// </summary>
public class ConnectedMailboxProbeTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static ConnectedMailbox CreateMailbox() =>
		ConnectedMailbox.Create(
			Guid.NewGuid(),
			"owner@gmail.com",
			FilterFormat.Gmail,
			new byte[32],
			Now
		);

	[Fact]
	public void TryVerify_WithTheLatestCode_ConnectsTheMailbox()
	{
		var mailbox = CreateMailbox();
		mailbox.RegenerateVerificationCode("VRFYX7K29Q4M");

		Assert.True(mailbox.TryVerify("VRFYX7K29Q4M", Now));
		Assert.Equal(EmailConnectionState.Connected, mailbox.State);
		Assert.Equal(Now, mailbox.VerifiedAt);
	}

	[Fact]
	public void TryVerify_BeforeAnyProbe_ProvesNothing()
	{
		var mailbox = CreateMailbox();

		Assert.False(mailbox.TryVerify("VRFYX7K29Q4M", Now));
		Assert.Equal(EmailConnectionState.Pending, mailbox.State);
	}

	[Fact]
	public void TryVerify_WithAnOlderCode_ProvesNothing()
	{
		var mailbox = CreateMailbox();
		mailbox.RegenerateVerificationCode("VRFYX7K29Q4M");
		mailbox.RegenerateVerificationCode("VRFY00000000");

		Assert.False(mailbox.TryVerify("VRFYX7K29Q4M", Now));
		Assert.True(mailbox.TryVerify("VRFY00000000", Now));
	}

	[Fact]
	public void TryVerify_WhenAlreadyConnected_KeepsTheFirstVerification()
	{
		var mailbox = CreateMailbox();
		mailbox.RegenerateVerificationCode("VRFYX7K29Q4M");
		mailbox.TryVerify("VRFYX7K29Q4M", Now);

		Assert.True(mailbox.TryVerify("VRFYX7K29Q4M", Now.AddMinutes(5)));
		Assert.Equal(Now, mailbox.VerifiedAt);
	}

	[Fact]
	public void SetProbeKeywords_TrimsAndDropsBlanks()
	{
		var mailbox = CreateMailbox();

		mailbox.SetProbeKeywords(["  bonifico in ingresso ", "", "accredito"]);

		Assert.Equal(["bonifico in ingresso", "accredito"], mailbox.ProbeKeywords);
	}

	[Fact]
	public void SetProbeKeywords_Empty_MeansTheMarker()
	{
		var mailbox = CreateMailbox();
		mailbox.SetProbeKeywords(["accredito"]);

		mailbox.SetProbeKeywords([]);

		Assert.Empty(mailbox.ProbeKeywords);
	}

	/// <summary>
	/// The words go out in mail to an address nobody verified: a few short
	/// lines satisfy a filter, and anything more could carry a message.
	/// </summary>
	[Theory]
	[InlineData(6, 10)]
	[InlineData(1, 61)]
	public void SetProbeKeywords_RefusesMoreThanAFilterNeeds(int count, int length)
	{
		var mailbox = CreateMailbox();
		var keywords = Enumerable.Repeat(new string('a', length), count).ToArray();

		Assert.Throws<ArgumentException>(() => mailbox.SetProbeKeywords(keywords));
		Assert.Empty(mailbox.ProbeKeywords);
	}

	[Fact]
	public void SetProbeKeywords_RefusesALineBreak()
	{
		var mailbox = CreateMailbox();

		Assert.Throws<ArgumentException>(() => mailbox.SetProbeKeywords(["riga\nnuova"]));
	}
}
