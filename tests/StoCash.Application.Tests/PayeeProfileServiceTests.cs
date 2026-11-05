using StoCash.Application.Mailboxes;
using StoCash.Application.Payouts;
using StoCash.Application.Profiles;
using StoCash.Domain.Profiles;

namespace StoCash.Application.Tests;

public class PayeeProfileServiceTests : IDisposable
{
	private static readonly DateTimeOffset Now = new(2026, 9, 1, 12, 0, 0, TimeSpan.Zero);

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _time = new(Now);
	private readonly PayeeProfileService _sut;
	private readonly PayoutAccountService _accounts;

	public PayeeProfileServiceTests()
	{
		_sut = new PayeeProfileService(_database.Context, _time);
		_accounts = new PayoutAccountService(
			_database.Context,
			_time,
			new MailboxRemovalService(_database.Context)
		);
	}

	public void Dispose() => _database.Dispose();

	private async Task<Guid> AccountAsync(Guid owner) =>
		(await _accounts.CreateAsync(owner, "PayPal", new PayoutDetails(PayPalHandle: "anna"))).Id;

	private async Task<SaveProfileResult> SaveAsync(
		Guid owner,
		string slug,
		params Guid[] accounts
	) => await _sut.SaveAsync(owner, new ProfileDraft(slug, "Anna", null, accounts, true));

	[Fact]
	public async Task SaveAsync_RefusesASlugAnotherOwnerHolds()
	{
		var anna = Guid.NewGuid();
		var bruno = Guid.NewGuid();
		await SaveAsync(anna, "anna", await AccountAsync(anna));

		var result = await SaveAsync(bruno, "Anna", await AccountAsync(bruno));

		Assert.Equal(SaveProfileStatus.SlugTaken, result.Status);
	}

	[Fact]
	public async Task SaveAsync_RefusesToShowSomeoneElsesAccount()
	{
		var anna = Guid.NewGuid();
		var foreign = await AccountAsync(Guid.NewGuid());

		var result = await SaveAsync(anna, "anna", foreign);

		Assert.Equal(SaveProfileStatus.InvalidAccounts, result.Status);
	}

	[Fact]
	public async Task FindPublicAsync_ShowsTheChosenAccountsInOrder_AndHidesUnpublished()
	{
		var anna = Guid.NewGuid();
		var first = await AccountAsync(anna);
		var second = await AccountAsync(anna);
		await SaveAsync(anna, "anna", second, first);

		var open = await _sut.FindPublicAsync("anna", null);
		Assert.Equal(PublicProfileStatus.Open, open.Status);
		Assert.Equal([second, first], open.Accounts!.Select(account => account.Id));

		await _sut.SaveAsync(anna, new ProfileDraft("anna", "Anna", null, [first], false));
		Assert.Equal(
			PublicProfileStatus.NotFound,
			(await _sut.FindPublicAsync("anna", null)).Status
		);
	}

	[Fact]
	public async Task UnlockAsync_PersistsTheLockoutAcrossRequests()
	{
		var anna = Guid.NewGuid();
		await SaveAsync(anna, "anna", await AccountAsync(anna));
		await _sut.SetPasscodeAsync(anna, "482915");

		for (var attempt = 0; attempt < PayeeProfile.MaxFailedAttempts; attempt++)
		{
			await _sut.UnlockAsync("anna", "000000");
		}

		// A fresh context proves the counter was saved, not just held in memory.
		_database.Context.ChangeTracker.Clear();
		var result = await _sut.UnlockAsync("anna", "482915");

		Assert.Equal(PasscodeCheck.LockedOut, result.Check);
	}

	[Fact]
	public async Task UnlockAsync_TheTokenItIssuesOpensThePage()
	{
		var anna = Guid.NewGuid();
		await SaveAsync(anna, "anna", await AccountAsync(anna));
		await _sut.SetPasscodeAsync(anna, "482915");

		Assert.Equal(
			PublicProfileStatus.NeedsPasscode,
			(await _sut.FindPublicAsync("anna", null)).Status
		);

		var unlocked = await _sut.UnlockAsync("anna", "482915");

		Assert.Equal(
			PublicProfileStatus.Open,
			(await _sut.FindPublicAsync("anna", unlocked.AccessToken)).Status
		);
	}
}
