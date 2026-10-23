using System.Text;

namespace StoCash.Domain.Tests;

public class ConnectedMailboxTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static readonly byte[] Key = Encoding.UTF8.GetBytes("a-server-key");

	private static ConnectedMailbox CreateMailbox(string address = "user@gmail.com") =>
		ConnectedMailbox.Create(Guid.NewGuid(), address, FilterFormat.Gmail, Key, Now);

	[Fact]
	public void Create_StartsPendingWithADerivedAddress()
	{
		var mailbox = CreateMailbox();

		Assert.Equal(EmailConnectionState.Pending, mailbox.State);
		Assert.Null(mailbox.VerifiedAt);
		Assert.Equal(IngestAddress.LocalPartFor(mailbox.Id, Key), mailbox.IngestLocalPart);
	}

	[Fact]
	public void Create_TrimsTheAddress()
	{
		var mailbox = CreateMailbox("  user@gmail.com  ");

		Assert.Equal("user@gmail.com", mailbox.Address);
	}

	[Fact]
	public void IngestAddressOn_JoinsTheLocalPartToTheConfiguredDomain()
	{
		var mailbox = CreateMailbox();

		Assert.Equal(
			$"{mailbox.IngestLocalPart}@in.sto.cash",
			mailbox.IngestAddressOn("in.sto.cash")
		);
	}

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	public void Create_RejectsAnEmptyAddress(string address) =>
		Assert.Throws<ArgumentException>(() => CreateMailbox(address));

	[Fact]
	public void Create_RejectsAnEmptyOwner() =>
		Assert.Throws<ArgumentException>(() =>
			ConnectedMailbox.Create(Guid.Empty, "user@gmail.com", FilterFormat.Gmail, Key, Now)
		);

	[Fact]
	public void MarkConnected_RecordsWhenAndReportsTheChange()
	{
		var mailbox = CreateMailbox();

		Assert.True(mailbox.MarkConnected(Now));
		Assert.Equal(EmailConnectionState.Connected, mailbox.State);
		Assert.Equal(Now, mailbox.VerifiedAt);
	}

	/// <summary>
	/// A second probe for a mailbox already proven must not rewrite the row, or
	/// idempotent ingestion would keep touching the database for nothing.
	/// </summary>
	[Fact]
	public void MarkConnected_IsANoOpTheSecondTime()
	{
		var mailbox = CreateMailbox();
		mailbox.MarkConnected(Now);

		Assert.False(mailbox.MarkConnected(Now.AddDays(1)));
		Assert.Equal(Now, mailbox.VerifiedAt);
	}

	/// <summary>
	/// The backfill door for rows the migration created without an address. It
	/// must never overwrite one that already exists: the address is what an
	/// installed Gmail filter forwards to, and changing it silently would stop
	/// every notification that mailbox carries.
	/// </summary>
	[Fact]
	public void TryDeriveIngestLocalPart_RefusesToReplaceAnExistingOne()
	{
		var mailbox = CreateMailbox();
		var original = mailbox.IngestLocalPart;

		Assert.False(mailbox.TryDeriveIngestLocalPart(Encoding.UTF8.GetBytes("a-different-key")));
		Assert.Equal(original, mailbox.IngestLocalPart);
	}
}
