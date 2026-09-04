using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

/// <summary>
/// The last onboarding step: the user says they have installed the filter and
/// StoCash sends the probe that has to come back through it.
///
/// Sending it any earlier is the bug this ordering fixes — at creation the
/// filter does not exist yet, so the probe was never forwarded and the source
/// stayed Pending for ever on the default path.
/// </summary>
public class NotificationSourceServiceProbeTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _timeProvider = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);
	private readonly FakeEmailSender _emailSender = new();
	private readonly NotificationSourceService _sut;
	private readonly Guid _fastmail;
	private readonly Guid _selfHosted;

	public NotificationSourceServiceProbeTests()
	{
		_sut = CreateService(DeploymentMode.Cloud);
		_fastmail = AddMailbox("user@fastmail.com");
		_selfHosted = AddMailbox("user@example.com");
	}

	private Guid AddMailbox(string address) =>
		TestMailboxes.AddAsync(_database.Context, Owner, address).GetAwaiter().GetResult().Id;

	private NotificationSourceService CreateService(DeploymentMode mode) =>
		new(
			_database.Context,
			_timeProvider,
			new VerificationProbeSender(_emailSender, NullLogger<VerificationProbeSender>.Instance),
			TestMailboxes.Service(_database.Context, _timeProvider, mode),
			Options.Create(new DeploymentOptions { Mode = mode })
		);

	private Task<NotificationSource> CreateSourceAsync(NotificationSourceService service) =>
		service.CreateAsync(Owner, _fastmail, "PayPal", "service@paypal.com", FilterFormat.Sieve);

	[Fact]
	public async Task SendProbeAsync_SendsTheFirstProbeToTheMailboxItsFilterRunsIn()
	{
		var source = await CreateSourceAsync(_sut);
		Assert.Empty(_emailSender.SentMessages);

		var updated = await _sut.SendProbeAsync(Owner, source.Id);

		Assert.NotNull(updated);
		var probe = Assert.Single(_emailSender.SentMessages);
		Assert.Equal("user@fastmail.com", probe.To);
		Assert.Contains(FilterMarker.VerifyMarker, probe.Subject);
		Assert.Contains(updated.VerificationCode, probe.Subject);
	}

	/// <summary>
	/// Every send mints a fresh code, so the same call is also the recovery
	/// path for a filter that turned out to be wrong.
	/// </summary>
	[Fact]
	public async Task SendProbeAsync_RegeneratesTheCodeOnEverySend()
	{
		var source = await CreateSourceAsync(_sut);

		var first = await _sut.SendProbeAsync(Owner, source.Id);
		var firstCode = first!.VerificationCode;
		var second = await _sut.SendProbeAsync(Owner, source.Id);

		Assert.NotEqual(firstCode, second!.VerificationCode);
		Assert.Equal(2, _emailSender.SentMessages.Count);
		Assert.All(_emailSender.SentMessages, m => Assert.Equal("user@fastmail.com", m.To));
	}

	/// <summary>
	/// The source is already persisted by the time the probe goes out, so an
	/// SMTP failure must leave it usable and retryable rather than surface as
	/// a fault.
	/// </summary>
	[Fact]
	public async Task SendProbeAsync_LeavesTheSourceIntact_WhenSendingFails()
	{
		var source = await CreateSourceAsync(_sut);
		_emailSender.ShouldThrow = true;

		var updated = await _sut.SendProbeAsync(Owner, source.Id);

		Assert.NotNull(updated);
		Assert.Equal(EmailConnectionState.Pending, updated.State);
		Assert.Empty(_emailSender.SentMessages);
	}

	[Fact]
	public async Task SendProbeAsync_ReturnsNull_ForUnknownId()
	{
		var result = await _sut.SendProbeAsync(Owner, Guid.NewGuid());

		Assert.Null(result);
	}

	[Fact]
	public async Task SendProbeAsync_InSelfHostedMode_IsANoOp()
	{
		var sut = CreateService(DeploymentMode.SelfHosted);
		var source = await sut.CreateAsync(
			Owner,
			_selfHosted,
			"Fineco",
			"@finecobank.com",
			FilterFormat.Manual
		);
		var originalCode = source.VerificationCode;

		var result = await sut.SendProbeAsync(Owner, source.Id);

		Assert.NotNull(result);
		Assert.Equal(originalCode, result.VerificationCode);
		Assert.Empty(_emailSender.SentMessages);
	}

	public void Dispose() => _database.Dispose();
}
