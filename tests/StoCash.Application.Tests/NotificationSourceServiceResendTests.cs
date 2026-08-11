using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

public class NotificationSourceServiceResendTests : IDisposable
{
	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _timeProvider = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);
	private readonly FakeEmailSender _emailSender = new();
	private readonly NotificationSourceService _sut;

	public NotificationSourceServiceTests()
	{
		_sut = CreateService(DeploymentMode.Cloud);
	}

	private NotificationSourceService CreateService(DeploymentMode mode) =>
		new(
			_database.Context,
			_timeProvider,
			new VerificationProbeSender(
				_emailSender,
				NullLogger<VerificationProbeSender>.Instance
			),
			Options.Create(new DeploymentOptions { Mode = mode })
		);

	[Fact]
	public async Task ResendVerificationAsync_RegeneratesCodeAndSendsNewProbeToStoredMailbox()
	{
		var source = await _sut.CreateAsync(
			"PayPal",
			"service@paypal.com",
			FilterFormat.Sieve,
			"user@fastmail.com"
		);
		var originalCode = source.VerificationCode;

		var updated = await _sut.ResendVerificationAsync(source.Id);

		Assert.NotNull(updated);
		Assert.NotEqual(originalCode, updated.VerificationCode);
		Assert.Equal(2, _emailSender.SentMessages.Count);
		Assert.All(_emailSender.SentMessages, m => Assert.Equal("user@fastmail.com", m.To));
	}

	[Fact]
	public async Task ResendVerificationAsync_ReturnsNull_ForUnknownId()
	{
		var result = await _sut.ResendVerificationAsync(Guid.NewGuid());

		Assert.Null(result);
	}

	[Fact]
	public async Task ResendVerificationAsync_InSelfHostedMode_IsANoOp()
	{
		var sut = CreateService(DeploymentMode.SelfHosted);
		var source = await sut.CreateAsync(
			"Fineco",
			"@finecobank.com",
			FilterFormat.Manual,
			"user@example.com"
		);
		var originalCode = source.VerificationCode;

		var result = await sut.ResendVerificationAsync(source.Id);

		Assert.NotNull(result);
		Assert.Equal(originalCode, result.VerificationCode);
		Assert.Empty(_emailSender.SentMessages);
	}

	public void Dispose() => _database.Dispose();
}
