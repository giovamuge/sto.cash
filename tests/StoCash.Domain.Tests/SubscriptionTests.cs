using StoCash.Domain.Plans;

namespace StoCash.Domain.Tests;

public sealed class SubscriptionTests
{
	private static readonly DateTimeOffset Now = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

	[Fact]
	public void Pro_holds_until_the_instant_it_ends_and_not_after()
	{
		var subscription = Subscription.Create(Guid.NewGuid(), Now.AddDays(30), Now);

		Assert.Equal(Plan.Pro, subscription.PlanAt(Now.AddDays(29)));
		Assert.Equal(Plan.Free, subscription.PlanAt(Now.AddDays(30)));
	}

	[Fact]
	public void Extending_moves_the_end_either_way()
	{
		var subscription = Subscription.Create(Guid.NewGuid(), Now.AddDays(30), Now);

		subscription.Extend(Now.AddDays(-1), Now);

		Assert.Equal(Plan.Free, subscription.PlanAt(Now));
	}

	[Fact]
	public void A_subscription_needs_an_account() =>
		Assert.Throws<ArgumentException>(() => Subscription.Create(Guid.Empty, Now, Now));

	[Fact]
	public void Free_is_limited_and_pro_has_the_bank_feed()
	{
		Assert.Equal(PlanLimits.Free, PlanLimits.For(Plan.Free));
		Assert.False(PlanLimits.Free.BankFeed);
		Assert.True(PlanLimits.For(Plan.Pro).BankFeed);
		Assert.Null(PlanLimits.Pro.PaymentsPerMonth);
	}
}
