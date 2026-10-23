namespace StoCash.Application.Tests;

public class ConnectedMailboxServiceTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _timeProvider = new(Now);

	private ConnectedMailboxService Service(DeploymentMode mode = DeploymentMode.Cloud) =>
		TestMailboxes.Service(_database.Context, _timeProvider, mode);

	[Fact]
	public async Task CreateAsync_DerivesAnIngestAddressAndStartsPending()
	{
		var mailbox = await Service().CreateAsync(Owner, "user@gmail.com", FilterFormat.Gmail);

		Assert.Equal(EmailConnectionState.Pending, mailbox.State);
		Assert.Equal(
			IngestAddressStatus.Resolved,
			IngestAddress.ResolveLocalPart(mailbox.IngestLocalPart).Status
		);
	}

	[Fact]
	public async Task CreateAsync_NormalizesTheAddress()
	{
		var mailbox = await Service().CreateAsync(Owner, "  User@Gmail.com ", FilterFormat.Gmail);

		Assert.Equal("user@gmail.com", mailbox.Address);
	}

	/// <summary>
	/// Registering the same inbox twice must not hand its owner two ingest
	/// addresses: whichever filter they installed would then be forwarding to
	/// an address the other half of the app no longer looks for.
	/// </summary>
	[Fact]
	public async Task CreateAsync_IsIdempotentPerOwnerAndAddress()
	{
		var service = Service();

		var first = await service.CreateAsync(Owner, "user@gmail.com", FilterFormat.Gmail);
		var second = await service.CreateAsync(Owner, "USER@gmail.com", FilterFormat.Sieve);

		Assert.Equal(first.Id, second.Id);
		Assert.Equal(first.IngestLocalPart, second.IngestLocalPart);
		Assert.Single(await service.ListAsync(Owner));
	}

	/// <summary>
	/// Two customers forwarding from the same provider are still two mailboxes
	/// with two addresses — that separation is the whole point.
	/// </summary>
	[Fact]
	public async Task CreateAsync_GivesTwoOwnersDistinctAddressesForTheSameInbox()
	{
		var service = Service();
		var other = Guid.NewGuid();

		var mine = await service.CreateAsync(Owner, "shared@gmail.com", FilterFormat.Gmail);
		var theirs = await service.CreateAsync(other, "shared@gmail.com", FilterFormat.Gmail);

		Assert.NotEqual(mine.IngestLocalPart, theirs.IngestLocalPart);
	}

	/// <summary>
	/// SelfHosted has no untrusted forwarding hop: the operator's own IMAP
	/// credentials already prove mailbox access.
	/// </summary>
	[Fact]
	public async Task CreateAsync_InSelfHostedMode_ConnectsImmediately()
	{
		var mailbox = await Service(DeploymentMode.SelfHosted)
			.CreateAsync(Owner, "ops@example.com", FilterFormat.Manual);

		Assert.Equal(EmailConnectionState.Connected, mailbox.State);
		Assert.Equal(Now, mailbox.VerifiedAt);
	}

	[Fact]
	public async Task GetAsync_DoesNotReturnAnotherOwnersMailbox()
	{
		var service = Service();
		var mine = await service.CreateAsync(Owner, "user@gmail.com", FilterFormat.Gmail);

		Assert.Null(await service.GetAsync(Guid.NewGuid(), mine.Id));
	}

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	public async Task CreateAsync_RejectsAnEmptyAddress(string address) =>
		await Assert.ThrowsAsync<ArgumentException>(() =>
			Service().CreateAsync(Owner, address, FilterFormat.Gmail)
		);

	public void Dispose() => _database.Dispose();
}
