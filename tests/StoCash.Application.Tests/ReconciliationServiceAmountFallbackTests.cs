using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

public class ReconciliationServiceAmountFallbackTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _timeProvider = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);
	private readonly PaymentService _paymentService;
	private readonly ReconciliationService _sut;

	private readonly PaymentOptions _paymentOptions = new() { Expiration = TimeSpan.FromHours(1) };

	public ReconciliationServiceAmountFallbackTests()
	{
		var options = Options.Create(_paymentOptions);
		_paymentService = new PaymentService(_database.Context, _timeProvider, options);
		_sut = new ReconciliationService(
			_database.Context,
			new PaymentCandidateResolver(_database.Context, options),
			TestCallbackNotifier.Unused(),
			_timeProvider,
			TestOptions.Reconciliation(),
			TestOptions.Deployment()
		);
	}

	private PaymentNotification NotificationFor(
		Payment payment,
		decimal? amount = null,
		string? currency = null
	) => new("TestBank", payment.Token, amount, currency, null, null, _timeProvider.GetUtcNow());

	[Fact]
	public async Task ReconcileAsync_WithUniqueAmountAndCurrencyMatch_TransitionsPendingToPaid()
	{
		var payment = await _paymentService.CreateAsync(Owner, 42.50m, "EUR");

		var notification = new PaymentNotification(
			"TestBank",
			null,
			42.50m,
			"EUR",
			null,
			null,
			_timeProvider.GetUtcNow()
		);
		var result = await _sut.ReconcileAsync(notification, Owner);

		Assert.Equal(ReconciliationOutcome.Matched, result.Outcome);
		var stored = await _database.Context.Payments.FindAsync(payment.Id);
		Assert.Equal(PaymentStatus.Paid, stored!.Status);
	}

	[Fact]
	public async Task ReconcileAsync_WithAmbiguousAmountMatch_FlagsAllCandidatesForReview()
	{
		var payment1 = await _paymentService.CreateAsync(Owner, 42.50m, "EUR");
		var payment2 = await _paymentService.CreateAsync(Owner, 42.50m, "EUR");

		var notification = new PaymentNotification(
			"TestBank",
			null,
			42.50m,
			"EUR",
			null,
			null,
			_timeProvider.GetUtcNow()
		);
		var result = await _sut.ReconcileAsync(notification, Owner);

		Assert.Equal(ReconciliationOutcome.Ambiguous, result.Outcome);
		Assert.Equal(
			PaymentStatus.NeedsReview,
			(await _database.Context.Payments.FindAsync(payment1.Id))!.Status
		);
		Assert.Equal(
			PaymentStatus.NeedsReview,
			(await _database.Context.Payments.FindAsync(payment2.Id))!.Status
		);
	}

	[Fact]
	public async Task ReconcileAsync_WithNoTokenAndNoCandidates_ReturnsNoCandidateFound()
	{
		var notification = new PaymentNotification(
			"TestBank",
			null,
			42.50m,
			"EUR",
			null,
			null,
			_timeProvider.GetUtcNow()
		);

		var result = await _sut.ReconcileAsync(notification, Owner);

		Assert.Equal(ReconciliationOutcome.NoCandidateFound, result.Outcome);
	}

	[Fact]
	public async Task ReconcileAsync_WithCandidateOutsideFallbackWindow_ReturnsNoCandidateFound()
	{
		var options = Options.Create(
			new PaymentOptions
			{
				Expiration = TimeSpan.FromHours(100),
				FallbackMatchWindow = TimeSpan.FromHours(1),
			}
		);
		var paymentService = new PaymentService(_database.Context, _timeProvider, options);
		var sut = new ReconciliationService(
			_database.Context,
			new PaymentCandidateResolver(_database.Context, options),
			TestCallbackNotifier.Unused(),
			_timeProvider,
			TestOptions.Reconciliation(),
			TestOptions.Deployment()
		);
		var payment = await paymentService.CreateAsync(Owner, 42.50m, "EUR");

		_timeProvider.Advance(TimeSpan.FromHours(2));
		var notification = new PaymentNotification(
			"TestBank",
			null,
			42.50m,
			"EUR",
			null,
			null,
			_timeProvider.GetUtcNow()
		);
		var result = await sut.ReconcileAsync(notification, Owner);

		Assert.Equal(ReconciliationOutcome.NoCandidateFound, result.Outcome);
		var stored = await _database.Context.Payments.FindAsync(payment.Id);
		Assert.Equal(PaymentStatus.Pending, stored!.Status);
	}

	public void Dispose() => _database.Dispose();
}
