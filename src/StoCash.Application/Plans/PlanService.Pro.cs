using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Plans;

namespace StoCash.Application.Plans;

// The operator's side: recording a yearly transfer that has arrived.
public sealed partial class PlanService
{
	/// <summary>
	/// Puts the account on Pro until <paramref name="proUntil"/>, or back on
	/// Free when it is null. Run by the operator once the transfer is in.
	/// </summary>
	public async Task SetProUntilAsync(
		Guid ownerUserId,
		DateTimeOffset? proUntil,
		CancellationToken cancellationToken = default
	)
	{
		var now = timeProvider.GetUtcNow();
		var subscription = await dbContext.Subscriptions.SingleOrDefaultAsync(
			entry => entry.OwnerUserId == ownerUserId,
			cancellationToken
		);

		switch (subscription, proUntil)
		{
			case (null, null):
				return;
			case (null, { } until):
				dbContext.Subscriptions.Add(Subscription.Create(ownerUserId, until, now));
				break;
			case (not null, null):
				dbContext.Subscriptions.Remove(subscription);
				break;
			case (not null, { } until):
				subscription.Extend(until, now);
				break;
		}

		await dbContext.SaveChangesAsync(cancellationToken);
	}
}
