using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

public class ReconciliationServiceTokenTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _timeProvider = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);
	private readonly PaymentService _paymentService;
	private readonly ReconciliationService _sut;

	private readonly PaymentOptions _paymentOptions = new() { Expiration = TimeSpan.FromHours(1) };

	public ReconciliationServiceTokenTests()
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
	public async Task ReconcileAsync_WithMatchingToken_TransitionsPendingToPaid()
	{
		var payment = await _paymentService.CreateAsync(Owner, 42.50m, "EUR");

		var result = await _sut.ReconcileAsync(NotificationFor(payment, 42.50m, "EUR"), Owner);

		Assert.Equal(ReconciliationOutcome.Matched, result.Outcome);
		var stored = await _database.Context.Payments.FindAsync(payment.Id);
		Assert.Equal(PaymentStatus.Paid, stored!.Status);
	}

	[Fact]
	public async Task ReconcileAsync_WithUnknownToken_ReturnsTokenNotFound()
	{
		var result = await _sut.ReconcileAsync(
			new PaymentNotification(
				"TestBank",
				"PAY00000000",
				null,
				null,
				null,
				null,
				_timeProvider.GetUtcNow()
			),
			Owner
		);

		Assert.Equal(ReconciliationOutcome.TokenNotFound, result.Outcome);
	}

	[Fact]
	public async Task ReconcileAsync_WithAmountMismatch_DoesNotChangePaymentStatus()
	{
		var payment = await _paymentService.CreateAsync(Owner, 42.50m, "EUR");

		var result = await _sut.ReconcileAsync(NotificationFor(payment, 10m, "EUR"), Owner);

		Assert.Equal(ReconciliationOutcome.AmountMismatch, result.Outcome);
		var stored = await _database.Context.Payments.FindAsync(payment.Id);
		Assert.Equal(PaymentStatus.Pending, stored!.Status);
	}

	[Fact]
	public async Task ReconcileAsync_WithCurrencyMismatch_DoesNotChangePaymentStatus()
	{
		var payment = await _paymentService.CreateAsync(Owner, 42.50m, "EUR");

		var result = await _sut.ReconcileAsync(NotificationFor(payment, 42.50m, "USD"), Owner);

		Assert.Equal(ReconciliationOutcome.CurrencyMismatch, result.Outcome);
		var stored = await _database.Context.Payments.FindAsync(payment.Id);
		Assert.Equal(PaymentStatus.Pending, stored!.Status);
	}

	[Fact]
	public async Task ReconcileAsync_ProcessingSameNotificationTwice_IsIdempotent()
	{
		var payment = await _paymentService.CreateAsync(Owner, 42.50m, "EUR");
		var notification = NotificationFor(payment, 42.50m, "EUR");

		var first = await _sut.ReconcileAsync(notification, Owner);
		var paidAtAfterFirst = (await _database.Context.Payments.FindAsync(payment.Id))!.PaidAt;

		_timeProvider.Advance(TimeSpan.FromMinutes(5));
		var second = await _sut.ReconcileAsync(notification, Owner);
		var paidAtAfterSecond = (await _database.Context.Payments.FindAsync(payment.Id))!.PaidAt;

		Assert.Equal(ReconciliationOutcome.Matched, first.Outcome);
		Assert.Equal(ReconciliationOutcome.AlreadyPaid, second.Outcome);
		Assert.Equal(paidAtAfterFirst, paidAtAfterSecond);

		var count = _database.Context.Payments.Count();
		Assert.Equal(1, count);
	}

	[Fact]
	public async Task ReconcileAsync_OnExpiredPayment_ReturnsExpiredAndDoesNotMarkPaid()
	{
		var options = Options.Create(new PaymentOptions { Expiration = TimeSpan.FromMinutes(10) });
		var paymentService = new PaymentService(_database.Context, _timeProvider, options);
		var payment = await paymentService.CreateAsync(Owner, 42.50m, "EUR");

		_timeProvider.Advance(TimeSpan.FromMinutes(15));
		var result = await _sut.ReconcileAsync(NotificationFor(payment, 42.50m, "EUR"), Owner);

		Assert.Equal(ReconciliationOutcome.Expired, result.Outcome);
		var stored = await _database.Context.Payments.FindAsync(payment.Id);
		Assert.Equal(PaymentStatus.Expired, stored!.Status);
		Assert.Null(stored.PaidAt);
	}

	public void Dispose() => _database.Dispose();

	/// <summary>
	/// The worker was down: the bank wrote before the request expired, and the
	/// message is processed after. The bank's time decides.
	/// </summary>
	[Fact]
	public async Task ReconcileAsync_NotificationSentBeforeExpiry_SettlesWhenProcessedAfter()
	{
		var options = Options.Create(new PaymentOptions { Expiration = TimeSpan.FromMinutes(10) });
		var paymentService = new PaymentService(_database.Context, _timeProvider, options);
		var payment = await paymentService.CreateAsync(Owner, 42.50m, "EUR");
		var sent = _timeProvider.GetUtcNow().AddMinutes(5);

		_timeProvider.Advance(TimeSpan.FromMinutes(30));
		var result = await _sut.ReconcileAsync(
			NotificationFor(payment, 42.50m, "EUR") with
			{
				ReceivedAt = sent,
			},
			Owner
		);

		Assert.Equal(ReconciliationOutcome.Matched, result.Outcome);
		var stored = await _database.Context.Payments.FindAsync(payment.Id);
		Assert.Equal(PaymentStatus.Paid, stored!.Status);
	}
}
