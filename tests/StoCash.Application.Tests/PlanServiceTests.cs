using Microsoft.Extensions.Options;
using StoCash.Application.Collections;
using StoCash.Application.Plans;
using StoCash.Domain.Plans;
using StoCash.Domain.Schedules;

namespace StoCash.Application.Tests;

public sealed class PlanServiceTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();
	private static readonly DateTimeOffset Now = new(2026, 3, 15, 12, 0, 0, TimeSpan.Zero);

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _time = new(Now);

	private PlanService Plans(DeploymentMode mode = DeploymentMode.Cloud) =>
		TestPlans.Service(_database.Context, _time, mode, "https://sto.cash/stocash/pro");

	private PaymentService Payments() =>
		new(_database.Context, _time, Options.Create(new PaymentOptions()));

	[Fact]
	public async Task A_new_cloud_account_is_on_free_with_its_limits_and_the_upgrade_link()
	{
		var status = await Plans().GetAsync(Owner);

		Assert.Equal(Plan.Free, status.Plan);
		Assert.Equal(PlanLimits.Free, status.Limits);
		Assert.Equal("https://sto.cash/stocash/pro", status.UpgradeUrl);
	}

	[Fact]
	public async Task Self_hosted_has_no_plan_and_no_limit()
	{
		var plans = Plans(DeploymentMode.SelfHosted);

		var status = await plans.GetAsync(Owner);

		Assert.Null(status.Plan);
		Assert.Null(status.UpgradeUrl);
		Assert.Null(await plans.PaymentsLeftAsync(Owner));
		Assert.True(await plans.AllowsBankFeedAsync(Owner));
	}

	[Fact]
	public async Task Payments_left_counts_this_months_live_payments_only()
	{
		var payments = Payments();
		await payments.CreateAsync(Owner, 10m, "EUR");
		await payments.CreateAsync(Owner, 10m, "EUR", test: true);
		await payments.CreateAsync(Guid.NewGuid(), 10m, "EUR");

		_time.SetUtcNow(Now.AddMonths(-1));
		await payments.CreateAsync(Owner, 10m, "EUR");
		_time.SetUtcNow(Now);

		Assert.Equal(PlanLimits.Free.PaymentsPerMonth - 1, await Plans().PaymentsLeftAsync(Owner));
	}

	[Fact]
	public async Task Pro_lasts_until_its_date_and_then_falls_back_to_free()
	{
		var plans = Plans();
		await plans.SetProUntilAsync(Owner, Now.AddDays(1));

		Assert.Equal(Plan.Pro, (await plans.GetAsync(Owner)).Plan);
		Assert.Null(await plans.PaymentsLeftAsync(Owner));
		Assert.True(await plans.AllowsBankFeedAsync(Owner));

		_time.SetUtcNow(Now.AddDays(2));

		Assert.Equal(Plan.Free, (await plans.GetAsync(Owner)).Plan);
		Assert.False(await plans.AllowsBankFeedAsync(Owner));
	}

	[Fact]
	public async Task Setting_free_removes_the_subscription()
	{
		var plans = Plans();
		await plans.SetProUntilAsync(Owner, Now.AddYears(1));

		await plans.SetProUntilAsync(Owner, null);

		Assert.Empty(_database.Context.Subscriptions);
		Assert.Equal(Plan.Free, (await plans.GetAsync(Owner)).Plan);
	}

	[Fact]
	public async Task Free_has_room_for_one_mailbox()
	{
		var plans = Plans();
		Assert.True(await plans.CanAddMailboxAsync(Owner));

		await TestMailboxes.AddAsync(_database.Context, Owner);

		Assert.False(await plans.CanAddMailboxAsync(Owner));
	}

	[Fact]
	public async Task A_schedule_issues_no_more_than_the_requests_left_this_month()
	{
		var payments = Payments();
		for (var index = 0; index < PlanLimits.Free.PaymentsPerMonth - 2; index++)
		{
			await payments.CreateAsync(Owner, 10m, "EUR");
		}

		// Weekly since January: far more than two occurrences are already due.
		var schedule = PaymentSchedule.Create(
			Owner,
			new ScheduleTerms(10m, "EUR"),
			Frequency.Weekly,
			1,
			new DateOnly(2026, 1, 5),
			null,
			Now
		);
		_database.Context.PaymentSchedules.Add(schedule);

		var issued = await new OccurrenceIssuer(payments, Plans()).IssueDueAsync(
			schedule,
			DateOnly.FromDateTime(Now.UtcDateTime),
			3,
			CancellationToken.None
		);

		Assert.Equal(2, issued);
	}

	public void Dispose() => _database.Dispose();
}
