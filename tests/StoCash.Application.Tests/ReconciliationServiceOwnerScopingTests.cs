using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

/// <summary>
/// The tokenless half of one rule: a notification may only ever settle a
/// payment belonging to the account it was attributed to. Amount, currency and
/// IBAN are shapes different customers' payments routinely share, so without
/// the scoping any of them would be enough to confirm a stranger's payment.
///
/// The token half is <see cref="ReconciliationServiceTokenOwnershipTests"/>.
/// </summary>
public class ReconciliationServiceOwnerScopingTests : IDisposable
{
	private static readonly Guid Anna = Guid.NewGuid();
	private static readonly Guid Marco = Guid.NewGuid();

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _timeProvider = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);
	private readonly PaymentService _paymentService;
	private readonly ReconciliationService _sut;

	private readonly IOptions<PaymentOptions> _paymentOptions = Options.Create(
		new PaymentOptions { Expiration = TimeSpan.FromHours(1) }
	);

	public ReconciliationServiceOwnerScopingTests()
	{
		_paymentService = new PaymentService(_database.Context, _timeProvider, _paymentOptions);
		_sut = Service(TestOptions.Deployment());
	}

	private ReconciliationService Service(IOptions<DeploymentOptions> deployment) =>
		new(
			_database.Context,
			new PaymentCandidateResolver(_database.Context, _paymentOptions),
			TestCallbackNotifier.Unused(),
			_timeProvider,
			TestOptions.Reconciliation(),
			deployment
		);

	private PaymentNotification Tokenless(decimal amount, string? iban = null) =>
		new("TestBank", null, amount, "EUR", iban, null, _timeProvider.GetUtcNow());

	/// <summary>
	/// The exact bug this scoping exists to prevent: two accounts each waiting
	/// on an identical amount, and a notification arriving for one of them.
	/// </summary>
	[Fact]
	public async Task AnAmountMatch_NeverSettlesAnotherAccountsPayment()
	{
		var annas = await _paymentService.CreateAsync(Anna, 42.50m, "EUR");
		var marcos = await _paymentService.CreateAsync(Marco, 42.50m, "EUR");

		var result = await _sut.ReconcileAsync(Tokenless(42.50m), Anna);

		Assert.Equal(ReconciliationOutcome.Matched, result.Outcome);
		Assert.Equal(annas.Id, result.PaymentId);

		var untouched = await _database.Context.Payments.FindAsync(marcos.Id);
		Assert.Equal(PaymentStatus.Pending, untouched!.Status);
	}

	/// <summary>
	/// Two identical amounts across two accounts are unambiguous once scoped.
	/// Before scoping this pair would have looked like a conflict and flagged
	/// both for manual review — including the one belonging to someone who has
	/// nothing to do with the notification.
	/// </summary>
	[Fact]
	public async Task AnAmountMatch_IsNotAmbiguousJustBecauseAnotherAccountMatchesToo()
	{
		await _paymentService.CreateAsync(Anna, 42.50m, "EUR");
		var marcos = await _paymentService.CreateAsync(Marco, 42.50m, "EUR");

		var result = await _sut.ReconcileAsync(Tokenless(42.50m), Anna);

		Assert.Equal(ReconciliationOutcome.Matched, result.Outcome);

		var untouched = await _database.Context.Payments.FindAsync(marcos.Id);
		Assert.Equal(PaymentStatus.Pending, untouched!.Status);
	}

	[Fact]
	public async Task AnIbanMatch_NeverSettlesAnotherAccountsPayment()
	{
		const string Iban = "IT60X0542811101000000123456";
		await _paymentService.CreateAsync(Anna, 10m, "EUR", Iban);
		var marcos = await _paymentService.CreateAsync(Marco, 10m, "EUR", Iban);

		var result = await _sut.ReconcileAsync(Tokenless(10m, Iban), Anna);

		Assert.Equal(ReconciliationOutcome.Matched, result.Outcome);

		var untouched = await _database.Context.Payments.FindAsync(marcos.Id);
		Assert.Equal(PaymentStatus.Pending, untouched!.Status);
	}

	[Fact]
	public async Task AnAmountMatch_FindsNothingWhenOnlyAnotherAccountIsWaiting()
	{
		await _paymentService.CreateAsync(Marco, 42.50m, "EUR");

		var result = await _sut.ReconcileAsync(Tokenless(42.50m), Anna);

		Assert.Equal(ReconciliationOutcome.NoCandidateFound, result.Outcome);
	}

	/// <summary>
	/// A message from a sender no source claims cannot be attributed, so the
	/// fallbacks must not run at all — searching every account's payments by
	/// amount is exactly what this guards against.
	/// </summary>
	[Fact]
	public async Task AnUnattributableMessage_DoesNotSearchAnyoneElsesPayments()
	{
		var annas = await _paymentService.CreateAsync(Anna, 42.50m, "EUR");

		var result = await _sut.ReconcileAsync(Tokenless(42.50m), ownerUserId: null);

		Assert.Equal(ReconciliationOutcome.SenderNotAttributable, result.Outcome);

		var untouched = await _database.Context.Payments.FindAsync(annas.Id);
		Assert.Equal(PaymentStatus.Pending, untouched!.Status);
	}

	public void Dispose() => _database.Dispose();
}
