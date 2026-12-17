namespace StoCash.Domain.Plans;

/// <summary>
/// How long an account is on Pro. Pro is paid by a yearly bank transfer, and
/// the operator records it by hand once the transfer has arrived — sto.cash
/// charges no card and holds no money, so there is nothing to renew by itself.
///
/// No row is Free, and so is a row whose date has passed: an account that does
/// not renew falls back on its own, without a job to run.
/// </summary>
public sealed class Subscription
{
	public Guid OwnerUserId { get; private set; }

	/// <summary>The instant Pro ends.</summary>
	public DateTimeOffset ProUntil { get; private set; }

	public DateTimeOffset UpdatedAt { get; private set; }

	public static Subscription Create(Guid ownerUserId, DateTimeOffset proUntil, DateTimeOffset now)
	{
		if (ownerUserId == Guid.Empty)
		{
			throw new ArgumentException(
				"A subscription belongs to an account.",
				nameof(ownerUserId)
			);
		}

		var subscription = new Subscription { OwnerUserId = ownerUserId };
		subscription.Extend(proUntil, now);
		return subscription;
	}

	/// <summary>Sets when Pro ends, earlier or later: the operator's record is the truth.</summary>
	public void Extend(DateTimeOffset proUntil, DateTimeOffset now)
	{
		ProUntil = proUntil;
		UpdatedAt = now;
	}

	public Plan PlanAt(DateTimeOffset now) => ProUntil > now ? Plan.Pro : Plan.Free;

	private Subscription() { }
}
