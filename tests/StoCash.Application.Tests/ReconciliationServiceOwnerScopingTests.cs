using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

/// <summary>
/// The tokenless fallback tiers match on amount, currency and IBAN — shapes
/// that different customers' payments routinely share. These tests pin the
/// rule that keeps that from becoming a cross-account confirmation: a
/// notification may only ever settle a payment belonging to the account it was
/// attributed to.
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

	public ReconciliationServiceOwnerScopingTests()
	{
		var options = Options.Create(new PaymentOptions { Expiration = TimeSpan.FromHours(1) });
		_paymentService = new PaymentService(_database.Context, _timeProvider, options);
		_sut = new ReconciliationService(
			_database.Context,
			new PaymentCandidateResolver(_database.Context, options),
			TestCallbackNotifier.Unused(),
			_timeProvider,
			TestOptions.Reconciliation()
		);
	}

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

	/// <summary>
	/// The token is globally unique and is itself the proof, so it settles the
	/// payment it names regardless of which source the message came through.
	/// </summary>
	[Fact]
	public async Task ATokenMatch_StaysUnconditionalAcrossAccounts()
	{
		var marcos = await _paymentService.CreateAsync(Marco, 42.50m, "EUR");

		var notification = new PaymentNotification(
			"TestBank",
			marcos.Token,
			42.50m,
			"EUR",
			null,
			null,
			_timeProvider.GetUtcNow()
		);

		var result = await _sut.ReconcileAsync(notification, Anna);

		Assert.Equal(ReconciliationOutcome.Matched, result.Outcome);
		Assert.Equal(marcos.Id, result.PaymentId);
	}

	public void Dispose() => _database.Dispose();
}
