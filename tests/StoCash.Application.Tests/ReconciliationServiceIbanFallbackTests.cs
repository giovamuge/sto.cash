using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

public class ReconciliationServiceIbanFallbackTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _timeProvider = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);
	private readonly PaymentService _paymentService;
	private readonly ReconciliationService _sut;

	private readonly PaymentOptions _paymentOptions = new() { Expiration = TimeSpan.FromHours(1) };

	public ReconciliationServiceIbanFallbackTests()
	{
		var options = Options.Create(_paymentOptions);
		_paymentService = new PaymentService(_database.Context, _timeProvider, options);
		_sut = new ReconciliationService(
			_database.Context,
			new PaymentCandidateResolver(_database.Context, options),
			TestCallbackNotifier.Unused(),
			_timeProvider
		);
	}

	private PaymentNotification NotificationFor(
		Payment payment,
		decimal? amount = null,
		string? currency = null
	) => new("TestBank", payment.Token, amount, currency, null, null, _timeProvider.GetUtcNow());

	[Fact]
	public async Task ReconcileAsync_WithIbanMatch_TransitionsPendingToPaid()
	{
		const string iban = "IT60X0542811101000000123456";
		var payment = await _paymentService.CreateAsync(Owner, 42.50m, "EUR", iban);

		var notification = new PaymentNotification(
			"TestBank",
			null,
			42.50m,
			"EUR",
			iban,
			null,
			_timeProvider.GetUtcNow()
		);
		var result = await _sut.ReconcileAsync(notification, Owner);

		Assert.Equal(ReconciliationOutcome.Matched, result.Outcome);
		var stored = await _database.Context.Payments.FindAsync(payment.Id);
		Assert.Equal(PaymentStatus.Paid, stored!.Status);
	}

	[Fact]
	public async Task ReconcileAsync_WithAmbiguousIbanMatch_FlagsAllCandidatesForReview()
	{
		const string iban = "IT60X0542811101000000123456";
		var payment1 = await _paymentService.CreateAsync(Owner, 10m, "EUR", iban);
		var payment2 = await _paymentService.CreateAsync(Owner, 20m, "EUR", iban);

		var notification = new PaymentNotification(
			"TestBank",
			null,
			10m,
			"EUR",
			iban,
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

	public void Dispose() => _database.Dispose();
}
