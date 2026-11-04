using Microsoft.EntityFrameworkCore;

namespace StoCash.Infrastructure.Tests;

/// <summary>
/// Two writers that loaded the same payment: the worker settling it from a
/// notification while a relay retry, or the owner, does the same. The second
/// must not overwrite the first, and must not settle it a second time.
/// </summary>
public sealed class RowVersionTests : IDisposable
{
	private static readonly DateTimeOffset Now = new(2026, 11, 4, 9, 0, 0, TimeSpan.Zero);

	private readonly SqliteTestDatabase _database = new();

	[Fact]
	public async Task The_second_of_two_writers_of_the_same_payment_fails_instead_of_overwriting()
	{
		var id = await SeedAsync();
		var (first, second) = await LoadTwiceAsync(id);

		first.Payment.TryMarkPaid(10m, "EUR", Now, Now);
		await first.Context.SaveChangesAsync();
		second.Payment.TryMarkPaid(10m, "EUR", Now.AddMinutes(1), Now.AddMinutes(1));

		await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() =>
			second.Context.SaveChangesAsync()
		);
	}

	[Fact]
	public async Task A_change_saved_against_a_stale_row_is_judged_again_against_the_current_one()
	{
		var id = await SeedAsync();
		var (first, second) = await LoadTwiceAsync(id);

		first.Payment.TryMarkPaid(10m, "EUR", Now, Now);
		await first.Context.SaveChangesAsync();

		var result = await second.Context.SaveResolvingConflictsAsync(
			second.Payment,
			() => second.Payment.TryMarkPaid(10m, "EUR", Now.AddMinutes(1), Now.AddMinutes(1)),
			CancellationToken.None
		);

		Assert.Equal(PaymentMatchResult.AlreadyPaid, result);
		var stored = await _database.CreateContext().Payments.SingleAsync(p => p.Id == id);
		Assert.Equal(PaymentStatus.Paid, stored.Status);
		Assert.Equal(Now, stored.PaidAt);
	}

	private async Task<Guid> SeedAsync()
	{
		var payment = Payment.Create(
			Guid.NewGuid(),
			10m,
			"EUR",
			"PAYX7K29Q4M",
			Now,
			TimeSpan.FromDays(7)
		);
		_database.Context.Payments.Add(payment);
		await _database.Context.SaveChangesAsync();
		return payment.Id;
	}

	private async Task<(
		(StoCashDbContext Context, Payment Payment),
		(StoCashDbContext Context, Payment Payment)
	)> LoadTwiceAsync(Guid id)
	{
		var first = _database.CreateContext();
		var second = _database.CreateContext();
		return (
			(first, await first.Payments.SingleAsync(p => p.Id == id)),
			(second, await second.Payments.SingleAsync(p => p.Id == id))
		);
	}

	public void Dispose() => _database.Dispose();
}
