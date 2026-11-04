using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

/// <summary>An owner's payments over a throwaway database, for the tests that read them in pages.</summary>
internal sealed class PaymentLedger : IDisposable
{
	public static readonly Guid Owner = Guid.NewGuid();
	public static readonly DateTimeOffset Noon = new(2026, 5, 10, 12, 0, 0, TimeSpan.Zero);

	private readonly SqliteTestDatabase _database = new();
	private int _tokens;

	public PaymentLedger() =>
		Payments = new PaymentService(
			_database.Context,
			new FakeTimeProvider(Noon),
			Options.Create(new PaymentOptions())
		);

	public PaymentService Payments { get; }

	public StoCashDbContext Context => _database.Context;

	/// <summary>Adds one of the owner's payments, its clock written with the given offset.</summary>
	public async Task<Payment> AddAsync(DateTimeOffset createdAt, TimeSpan? offset = null) =>
		await AddAsync(Owner, offset is { } o ? createdAt.ToOffset(o) : createdAt);

	public async Task<Payment> AddAsync(Guid owner, DateTimeOffset createdAt)
	{
		var payment = Payment.Create(
			owner,
			10m,
			"EUR",
			$"PAY{++_tokens:D6}",
			createdAt,
			TimeSpan.FromDays(1)
		);
		_database.Context.Payments.Add(payment);
		await _database.Context.SaveChangesAsync();
		return payment;
	}

	public void Dispose() => _database.Dispose();
}
