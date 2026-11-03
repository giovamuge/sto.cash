using StoCash.Application.Mailboxes;
using StoCash.Application.Payouts;

namespace StoCash.Application.Tests;

public class PayoutAccountServiceTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _time = new(Now);
	private readonly PayoutAccountService _sut;

	public PayoutAccountServiceTests()
	{
		_sut = new PayoutAccountService(
			_database.Context,
			_time,
			new MailboxRemovalService(_database.Context)
		);
	}

	public void Dispose() => _database.Dispose();

	private Task<PayoutAccount> AddAsync(string name)
	{
		_time.Advance(TimeSpan.FromMinutes(1));
		return _sut.CreateAsync(Owner, name, new PayoutDetails(PayPalHandle: name));
	}

	[Fact]
	public async Task CreateAsync_MakesOnlyTheFirstAccountTheDefault()
	{
		var first = await AddAsync("first");
		var second = await AddAsync("second");

		Assert.True(first.IsDefault);
		Assert.False(second.IsDefault);
	}

	[Fact]
	public async Task DeleteAsync_HandsTheDefaultToTheOldestRemainingAccount()
	{
		var first = await AddAsync("first");
		var second = await AddAsync("second");
		await AddAsync("third");

		Assert.True(await _sut.DeleteAsync(Owner, first.Id));

		var remaining = await _sut.ListAsync(Owner);
		Assert.Equal(second.Id, Assert.Single(remaining, account => account.IsDefault).Id);
	}

	[Fact]
	public async Task UpdateAsync_EditsInPlaceAndKeepsTheDefault()
	{
		var account = await AddAsync("first");

		var updated = await _sut.UpdateAsync(
			Owner,
			account.Id,
			"Revolut",
			new PayoutDetails(RevolutHandle: "@anna")
		);

		Assert.NotNull(updated);
		Assert.Equal("anna", updated.RevolutHandle);
		Assert.Null(updated.PayPalHandle);
		Assert.True(updated.IsDefault);
	}

	[Fact]
	public async Task UpdateAsync_AnswersAnotherOwnersAccountAsMissing()
	{
		var account = await AddAsync("first");

		var updated = await _sut.UpdateAsync(
			Guid.NewGuid(),
			account.Id,
			"Hijack",
			new PayoutDetails(PayPalHandle: "thief")
		);

		Assert.Null(updated);
	}
}
