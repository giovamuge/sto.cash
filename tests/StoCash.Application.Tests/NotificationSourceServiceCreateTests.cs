using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

public class NotificationSourceServiceCreateTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _timeProvider = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);
	private readonly FakeEmailSender _emailSender = new();
	private readonly NotificationSourceService _sut;
	private readonly Guid _mailboxId;

	public NotificationSourceServiceCreateTests()
	{
		_sut = CreateService(DeploymentMode.Cloud);
		_mailboxId = TestMailboxes.AddAsync(_database.Context, Owner).GetAwaiter().GetResult().Id;
	}

	private NotificationSourceService CreateService(DeploymentMode mode) =>
		new(
			_database.Context,
			_timeProvider,
			TestMailboxes.Service(_database.Context, _timeProvider, mode, _emailSender),
			Options.Create(new DeploymentOptions { Mode = mode })
		);

	/// <summary>
	/// No probe at creation, deliberately. The user has not been shown the
	/// filter yet, let alone imported it, so a probe sent now could not be
	/// forwarded and verification would hang — which is exactly what used to
	/// happen on the default path.
	/// </summary>
	[Fact]
	public async Task CreateAsync_PersistsAPendingSourceAndSendsNoProbeYet()
	{
		var source = await _sut.CreateAsync(
			Owner,
			_mailboxId,
			"Intesa Sanpaolo",
			"@intesasanpaolo.it",
			FilterFormat.Gmail
		);

		var stored = await _database.Context.NotificationSources.FindAsync(source.Id);
		Assert.NotNull(stored);
		Assert.Equal(EmailConnectionState.Pending, stored.State);
		Assert.Equal(_mailboxId, stored.ConnectedMailboxId);
		Assert.Empty(_emailSender.SentMessages);
	}

	[Fact]
	public async Task CreateAsync_PersistsContentKeywords()
	{
		var source = await _sut.CreateAsync(
			Owner,
			_mailboxId,
			"Intesa Sanpaolo",
			"@intesasanpaolo.it",
			FilterFormat.Gmail,
			["bonifico in entrata", "pagamento ricevuto"]
		);

		var stored = await _database.Context.NotificationSources.FindAsync(source.Id);
		Assert.Equal(["bonifico in entrata", "pagamento ricevuto"], stored!.ContentKeywords);
	}

	[Fact]
	public async Task CreateAsync_PersistsExtractionLabels()
	{
		var source = await _sut.CreateAsync(
			Owner,
			_mailboxId,
			"Fineco",
			"@finecobank.com",
			FilterFormat.Manual,
			amountLabel: "Importo",
			ibanLabel: "IBAN mittente"
		);

		var stored = await _database.Context.NotificationSources.FindAsync(source.Id);
		Assert.Equal("Importo", stored!.AmountLabel);
		Assert.Equal("IBAN mittente", stored.IbanLabel);
	}

	[Fact]
	public async Task CreateAsync_InSelfHostedMode_ConnectsImmediatelyWithoutSendingProbe()
	{
		var sut = CreateService(DeploymentMode.SelfHosted);

		var source = await sut.CreateAsync(
			Owner,
			_mailboxId,
			"Fineco",
			"@finecobank.com",
			FilterFormat.Manual
		);

		var stored = await _database.Context.NotificationSources.FindAsync(source.Id);
		Assert.NotNull(stored);
		Assert.Equal(EmailConnectionState.Connected, stored.State);
		Assert.NotNull(stored.VerifiedAt);
		Assert.Empty(_emailSender.SentMessages);
	}

	/// <summary>
	/// A second account at the same bank shares the source: two sources with
	/// one sender on one mailbox could not be told apart by matching.
	/// </summary>
	[Fact]
	public async Task CreateAsync_ForASenderAlreadyOnTheMailbox_ReturnsTheExistingSource()
	{
		var first = await _sut.CreateAsync(
			Owner,
			_mailboxId,
			"Fineco",
			"@finecobank.com",
			FilterFormat.Gmail
		);

		var second = await _sut.CreateAsync(
			Owner,
			_mailboxId,
			"Fineco 2",
			" @finecobank.com ",
			FilterFormat.Gmail
		);

		Assert.Equal(first.Id, second.Id);
		Assert.Single(_database.Context.NotificationSources);
	}

	public void Dispose() => _database.Dispose();
}
