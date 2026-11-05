using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Payouts;

namespace StoCash.Infrastructure.Tests;

/// <summary>
/// One default account per owner is the database's rule, not only the
/// service's: two first accounts created at once must not both be it.
/// </summary>
public sealed class DefaultPayoutAccountTests : IDisposable
{
	private static readonly DateTimeOffset Now = new(2026, 11, 4, 9, 0, 0, TimeSpan.Zero);

	private readonly SqliteTestDatabase _database = new();

	[Fact]
	public async Task A_second_default_for_the_same_owner_is_refused_as_a_unique_violation()
	{
		var owner = Guid.NewGuid();
		_database.Context.PayoutAccounts.Add(Account(owner));
		await _database.Context.SaveChangesAsync();

		_database.Context.PayoutAccounts.Add(Account(owner));
		var refused = await Assert.ThrowsAsync<DbUpdateException>(() =>
			_database.Context.SaveChangesAsync()
		);

		Assert.True(refused.IsUniqueViolation());
	}

	[Fact]
	public async Task Each_owner_has_a_default_of_their_own()
	{
		_database.Context.PayoutAccounts.Add(Account(Guid.NewGuid()));
		_database.Context.PayoutAccounts.Add(Account(Guid.NewGuid()));

		await _database.Context.SaveChangesAsync();
	}

	private static PayoutAccount Account(Guid owner) =>
		PayoutAccount.Create(
			owner,
			"Conto",
			Now,
			new PayoutDetails(PayPalHandle: "anna"),
			isDefault: true
		);

	public void Dispose() => _database.Dispose();
}
