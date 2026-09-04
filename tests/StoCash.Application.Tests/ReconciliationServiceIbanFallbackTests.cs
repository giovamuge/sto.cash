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

	/// <summary>
	/// Two payments share the IBAN but only one shares the amount. Before the
	/// signals were ranked together the IBAN tier answered first and both were
	/// sent to manual review — including one the amount already ruled out.
	/// </summary>
	[Fact]
	public async Task ReconcileAsync_WithSharedIbanAndOneMatchingAmount_SettlesThatPayment()
	{
		const string Iban = "IT60X0542811101000000123456";
		var wanted = await _paymentService.CreateAsync(Owner, 10m, "EUR", Iban);
		var other = await _paymentService.CreateAsync(Owner, 20m, "EUR", Iban);

		var notification = new PaymentNotification(
			"TestBank",
			null,
			10m,
			"EUR",
			Iban,
			null,
			_timeProvider.GetUtcNow()
		);
		var result = await _sut.ReconcileAsync(notification, Owner);

		Assert.Equal(ReconciliationOutcome.Matched, result.Outcome);
		Assert.Equal(wanted.Id, result.PaymentId);
		Assert.Equal(
			PaymentStatus.Pending,
			(await _database.Context.Payments.FindAsync(other.Id))!.Status
		);
	}

	/// <summary>
	/// Nothing separates these two, so nothing is confirmed. This is the
	/// guarantee the ranking must not erode: a tie is a question for a person.
	/// </summary>
	[Fact]
	public async Task ReconcileAsync_WithIndistinguishableIbanMatches_FlagsAllCandidatesForReview()
	{
		const string Iban = "IT60X0542811101000000123456";
		var first = await _paymentService.CreateAsync(Owner, 10m, "EUR", Iban);
		var second = await _paymentService.CreateAsync(Owner, 10m, "EUR", Iban);

		var notification = new PaymentNotification(
			"TestBank",
			null,
			10m,
			"EUR",
			Iban,
			null,
			_timeProvider.GetUtcNow()
		);
		var result = await _sut.ReconcileAsync(notification, Owner);

		Assert.Equal(ReconciliationOutcome.Ambiguous, result.Outcome);
		Assert.Equal(
			PaymentStatus.NeedsReview,
			(await _database.Context.Payments.FindAsync(first.Id))!.Status
		);
		Assert.Equal(
			PaymentStatus.NeedsReview,
			(await _database.Context.Payments.FindAsync(second.Id))!.Status
		);
	}

	public void Dispose() => _database.Dispose();
}
