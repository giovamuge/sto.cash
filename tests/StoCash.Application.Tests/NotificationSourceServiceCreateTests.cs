using Microsoft.Extensions.Logging.Abstractions;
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
			new VerificationProbeSender(_emailSender, NullLogger<VerificationProbeSender>.Instance),
			TestMailboxes.Service(_database.Context, _timeProvider, mode),
			Options.Create(new DeploymentOptions { Mode = mode })
		);

	[Fact]
	public async Task CreateAsync_PersistsPendingSourceAndSendsProbeEmail()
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
		Assert.StartsWith("VRFY", stored.VerificationCode);

		var probe = Assert.Single(_emailSender.SentMessages);
		Assert.Equal("user@gmail.com", probe.To);
		Assert.Contains(FilterMarker.VerifyMarker, probe.Subject);
		Assert.Contains(stored.VerificationCode, probe.Subject);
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
	public async Task CreateAsync_StillPersistsSource_WhenProbeEmailFailsToSend()
	{
		_emailSender.ShouldThrow = true;

		var source = await _sut.CreateAsync(
			Owner,
			_mailboxId,
			"Revolut",
			"@revolut.com",
			FilterFormat.Manual
		);

		var stored = await _database.Context.NotificationSources.FindAsync(source.Id);
		Assert.NotNull(stored);
		Assert.Equal(EmailConnectionState.Pending, stored.State);
		Assert.Empty(_emailSender.SentMessages);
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

	public void Dispose() => _database.Dispose();
}
