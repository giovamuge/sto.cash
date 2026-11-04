using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

/// <summary>
/// One reconciliation service wired over a throwaway database, so the tests
/// that exercise it can be about what they assert instead of about six lines
/// of construction each.
/// </summary>
internal sealed class ReconciliationFixture : IDisposable
{
	private readonly SqliteTestDatabase _database = new();

	public ReconciliationFixture(PaymentOptions? paymentOptions = null)
	{
		var options = Options.Create(
			paymentOptions ?? new PaymentOptions { Expiration = TimeSpan.FromHours(1) }
		);

		Payments = new PaymentService(_database.Context, Time, options);
		Service = new ReconciliationService(
			_database.Context,
			new PaymentCandidateResolver(_database.Context, options),
			TestCallbackNotifier.Unused(),
			Time,
			TestOptions.Reconciliation(),
			TestOptions.Deployment()
		);
	}

	public FakeTimeProvider Time { get; } =
		new(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

	public PaymentService Payments { get; }

	public StoCashDbContext Context => _database.Context;

	public ReconciliationService Service { get; }

	public DateTimeOffset Now => Time.GetUtcNow();

	public async Task<PaymentStatus> StatusOf(Guid id) =>
		(await _database.Context.Payments.FindAsync(id))!.Status;

	public void Dispose() => _database.Dispose();
}
