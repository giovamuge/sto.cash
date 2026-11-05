using StoCash.Domain.Payouts;

namespace StoCash.Domain.Tests;

/// <summary>
/// Which bank source watches an account. Descriptive only — matching never
/// reads it — so the rule is that it is absent until deliberately set.
/// </summary>
public class PayoutAccountWatchTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static PayoutAccount Create() =>
		PayoutAccount.Create(Guid.NewGuid(), "Fineco", Now, new PayoutDetails(PayPalHandle: "a"));

	[Fact]
	public void A_new_account_is_watched_by_nothing() => Assert.Null(Create().NotificationSourceId);

	[Fact]
	public void WatchWith_SetsAndClearsTheSource()
	{
		var account = Create();
		var source = Guid.NewGuid();

		account.WatchWith(source);
		Assert.Equal(source, account.NotificationSourceId);

		account.WatchWith(null);
		Assert.Null(account.NotificationSourceId);
	}

	[Fact]
	public void WatchWith_AnEmptyId_Clears()
	{
		var account = Create();
		account.WatchWith(Guid.NewGuid());

		account.WatchWith(Guid.Empty);

		Assert.Null(account.NotificationSourceId);
	}
}
