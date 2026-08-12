using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

public class PaymentServiceTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _timeProvider = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);
	private readonly PaymentService _sut;

	public PaymentServiceTests()
	{
		var options = Options.Create(new PaymentOptions { Expiration = TimeSpan.FromHours(1) });
		_sut = new PaymentService(_database.Context, _timeProvider, options);
	}

	[Fact]
	public async Task CreateAsync_PersistsPendingPaymentWithSecureToken()
	{
		var payment = await _sut.CreateAsync(Owner, 25m, "EUR");

		var stored = await _database.Context.Payments.FindAsync(payment.Id);
		Assert.NotNull(stored);
		Assert.Equal(PaymentStatus.Pending, stored.Status);
		Assert.StartsWith("PAY", stored.Token);
		Assert.DoesNotContain('-', stored.Token);
		Assert.Equal(25m, stored.Amount);
		Assert.Equal("EUR", stored.Currency);
	}

	[Fact]
	public async Task CreateAsync_GeneratesUniqueTokensAcrossPayments()
	{
		var payments = new List<Payment>();
		for (var i = 0; i < 25; i++)
		{
			payments.Add(await _sut.CreateAsync(Owner, 10m, "EUR"));
		}

		var distinctTokens = payments.Select(p => p.Token).ToHashSet();
		Assert.Equal(payments.Count, distinctTokens.Count);
	}

	[Fact]
	public async Task CreateAsync_PersistsExpectedPayerIban()
	{
		var payment = await _sut.CreateAsync(Owner, 25m, "EUR", "IT60X0542811101000000123456");

		var stored = await _database.Context.Payments.FindAsync(payment.Id);
		Assert.Equal("IT60X0542811101000000123456", stored!.ExpectedPayerIban);
	}

	[Fact]
	public async Task ConfirmPaidAsync_OnNeedsReviewPayment_TransitionsToPaid()
	{
		var payment = await _sut.CreateAsync(Owner, 25m, "EUR");
		var stored = await _database.Context.Payments.FindAsync(payment.Id);
		stored!.FlagForReview(_timeProvider.GetUtcNow());
		await _database.Context.SaveChangesAsync();

		var outcome = await _sut.ConfirmPaidAsync(Owner, payment.Id);

		Assert.Equal(PaymentReviewResult.Applied, outcome.Result);
		Assert.Equal(PaymentStatus.Paid, outcome.Payment!.Status);
	}

	[Fact]
	public async Task ConfirmPaidAsync_OnUnknownPayment_ReturnsNotFound()
	{
		var outcome = await _sut.ConfirmPaidAsync(Owner, Guid.NewGuid());

		Assert.Equal(PaymentReviewResult.NotFound, outcome.Result);
		Assert.Null(outcome.Payment);
	}

	[Fact]
	public async Task ConfirmPaidAsync_OnPendingPayment_ReportsNotAwaitingReview()
	{
		var payment = await _sut.CreateAsync(Owner, 25m, "EUR");

		var outcome = await _sut.ConfirmPaidAsync(Owner, payment.Id);

		Assert.Equal(PaymentReviewResult.NotAwaitingReview, outcome.Result);
		Assert.Equal(PaymentStatus.Pending, outcome.Payment!.Status);
	}

	[Fact]
	public async Task DismissReviewAsync_OnNeedsReviewPayment_TransitionsToPending()
	{
		var payment = await _sut.CreateAsync(Owner, 25m, "EUR");
		var stored = await _database.Context.Payments.FindAsync(payment.Id);
		stored!.FlagForReview(_timeProvider.GetUtcNow());
		await _database.Context.SaveChangesAsync();

		var outcome = await _sut.DismissReviewAsync(Owner, payment.Id);

		Assert.Equal(PaymentReviewResult.Applied, outcome.Result);
		Assert.Equal(PaymentStatus.Pending, outcome.Payment!.Status);
	}

	public void Dispose() => _database.Dispose();
}
