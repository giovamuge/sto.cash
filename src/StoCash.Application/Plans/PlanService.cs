using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Domain.Plans;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Plans;

/// <summary>
/// The Cloud plans: which one an account is on, and whether it may create one
/// more of something. A self-hosted deployment is never limited.
///
/// Every check answers before the thing is created, and none of them takes
/// anything away: an account that falls back to Free keeps its mailboxes, its
/// payments and its bank connections, and only cannot add more.
/// </summary>
public sealed partial class PlanService(
	StoCashDbContext dbContext,
	TimeProvider timeProvider,
	IOptions<DeploymentOptions> deployment,
	IOptions<PlanOptions> options
)
{
	private bool IsCloud => deployment.Value.Mode == DeploymentMode.Cloud;

	public async Task<PlanStatus> GetAsync(
		Guid ownerUserId,
		CancellationToken cancellationToken = default
	)
	{
		var subscription = await FindAsync(ownerUserId, cancellationToken);
		var plan = IsCloud ? PlanOf(subscription) : (Plan?)null;

		return new PlanStatus(
			plan,
			subscription?.ProUntil,
			plan is { } current ? PlanLimits.For(current) : PlanLimits.Unlimited,
			await CountMailboxesAsync(ownerUserId, cancellationToken),
			await CountPaymentsThisMonthAsync(ownerUserId, cancellationToken),
			IsCloud ? options.Value.UpgradeUrl : null
		);
	}

	/// <summary>How many more payment requests this month; null when there is no limit.</summary>
	public async Task<int?> PaymentsLeftAsync(
		Guid ownerUserId,
		CancellationToken cancellationToken = default
	)
	{
		if ((await LimitsAsync(ownerUserId, cancellationToken)).PaymentsPerMonth is not { } limit)
		{
			return null;
		}

		var used = await CountPaymentsThisMonthAsync(ownerUserId, cancellationToken);
		return Math.Max(0, limit - used);
	}

	/// <summary>Whether one more mailbox may be connected.</summary>
	public async Task<bool> CanAddMailboxAsync(
		Guid ownerUserId,
		CancellationToken cancellationToken = default
	) =>
		(await LimitsAsync(ownerUserId, cancellationToken)).Mailboxes is not { } limit
		|| await CountMailboxesAsync(ownerUserId, cancellationToken) < limit;

	public async Task<bool> AllowsBankFeedAsync(
		Guid ownerUserId,
		CancellationToken cancellationToken = default
	) => (await LimitsAsync(ownerUserId, cancellationToken)).BankFeed;

	private async Task<PlanLimits> LimitsAsync(
		Guid ownerUserId,
		CancellationToken cancellationToken
	) =>
		IsCloud
			? PlanLimits.For(PlanOf(await FindAsync(ownerUserId, cancellationToken)))
			: PlanLimits.Unlimited;

	private Plan PlanOf(Subscription? subscription) =>
		subscription?.PlanAt(timeProvider.GetUtcNow()) ?? Plan.Free;

	private Task<Subscription?> FindAsync(Guid ownerUserId, CancellationToken cancellationToken) =>
		dbContext
			.Subscriptions.AsNoTracking()
			.SingleOrDefaultAsync(entry => entry.OwnerUserId == ownerUserId, cancellationToken);

	private Task<int> CountMailboxesAsync(Guid ownerUserId, CancellationToken cancellationToken) =>
		dbContext.ConnectedMailboxes.CountAsync(
			mailbox => mailbox.OwnerUserId == ownerUserId,
			cancellationToken
		);

	/// <summary>Live payments only: the query filter leaves test payments out.</summary>
	private Task<int> CountPaymentsThisMonthAsync(
		Guid ownerUserId,
		CancellationToken cancellationToken
	)
	{
		var now = timeProvider.GetUtcNow();
		var monthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);
		return dbContext.Payments.CountAsync(
			payment => payment.OwnerUserId == ownerUserId && payment.CreatedAt >= monthStart,
			cancellationToken
		);
	}
}
