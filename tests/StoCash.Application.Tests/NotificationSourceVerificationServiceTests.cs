using Microsoft.Extensions.Logging.Abstractions;

namespace StoCash.Application.Tests;

public class NotificationSourceVerificationServiceTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _timeProvider = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);
	private readonly NotificationSourceVerificationService _sut;

	public NotificationSourceVerificationServiceTests()
	{
		_sut = new NotificationSourceVerificationService(
			_database.Context,
			_timeProvider,
			NullLogger<NotificationSourceVerificationService>.Instance
		);
	}

	/// <summary>A Pending source on a mailbox whose latest probe carried this code.</summary>
	private async Task<NotificationSource> SeedPendingSourceAsync(string code)
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner);
		mailbox.RegenerateVerificationCode(code);
		var source = NotificationSource.Create(
			Owner,
			mailbox.Id,
			"TestBank",
			"@testbank.example",
			FilterFormat.Gmail,
			_timeProvider.GetUtcNow()
		);
		_database.Context.NotificationSources.Add(source);
		await _database.Context.SaveChangesAsync();
		return source;
	}

	[Fact]
	public async Task TryHandleAsync_WithMatchingCode_MarksSourceConnectedAndReturnsTrue()
	{
		var source = await SeedPendingSourceAsync("VRFYX7K29Q4M");
		var message = new EmailMessage(
			"stocash@example.com",
			"[StoCash-Verify] Codice di verifica: VRFYX7K29Q4M",
			"body",
			_timeProvider.GetUtcNow()
		);

		var handled = await _sut.TryHandleAsync(message);

		Assert.True(handled);
		var stored = await _database.Context.NotificationSources.FindAsync(source.Id);
		Assert.Equal(EmailConnectionState.Connected, stored!.State);
	}

	[Fact]
	public async Task TryHandleAsync_WithUnknownCode_ReturnsTrueWithoutChangingAnySource()
	{
		var source = await SeedPendingSourceAsync("VRFYX7K29Q4M");
		var message = new EmailMessage(
			"x@example.com",
			"[StoCash-Verify] VRFY00000000",
			"body",
			_timeProvider.GetUtcNow()
		);

		var handled = await _sut.TryHandleAsync(message);

		Assert.True(handled);
		var stored = await _database.Context.NotificationSources.FindAsync(source.Id);
		Assert.Equal(EmailConnectionState.Pending, stored!.State);
	}

	[Fact]
	public async Task TryHandleAsync_WithoutAnyCode_ReturnsFalse()
	{
		var message = new EmailMessage(
			"someone@example.com",
			"Payment received",
			"no code here",
			_timeProvider.GetUtcNow()
		);

		var handled = await _sut.TryHandleAsync(message);

		Assert.False(handled);
	}

	[Fact]
	public async Task TryHandleAsync_WhenAlreadyConnected_IsIdempotent()
	{
		var source = await SeedPendingSourceAsync("VRFYX7K29Q4M");
		var message = new EmailMessage(
			"stocash@example.com",
			"[StoCash-Verify] VRFYX7K29Q4M",
			"body",
			_timeProvider.GetUtcNow()
		);
		await _sut.TryHandleAsync(message);

		var handledAgain = await _sut.TryHandleAsync(message);

		Assert.True(handledAgain);
		var stored = await _database.Context.NotificationSources.FindAsync(source.Id);
		Assert.Equal(EmailConnectionState.Connected, stored!.State);
	}

	[Fact]
	public async Task RecordArrivalAsync_KeepsOnlyTheFirstArrival()
	{
		var source = await SeedPendingSourceAsync("VRFYX7K29Q4M");
		var first = _timeProvider.GetUtcNow();

		await _sut.RecordArrivalAsync(source.Id);
		_timeProvider.Advance(TimeSpan.FromDays(3));
		await _sut.RecordArrivalAsync(source.Id);

		_database.Context.ChangeTracker.Clear();
		var stored = await _database.Context.NotificationSources.FindAsync(source.Id);
		Assert.Equal(first, stored!.FirstNotificationAt);
	}

	public void Dispose() => _database.Dispose();
}
