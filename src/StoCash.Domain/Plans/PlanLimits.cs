namespace StoCash.Domain.Plans;

/// <summary>
/// The limits of one plan. A null limit is no limit.
///
/// They live in code, not in configuration: a plan is a promise made on the
/// pricing page, and a promise that changes with an environment variable is
/// not one. Changing them is a release, like any other change of terms.
/// </summary>
/// <param name="Mailboxes">Connected mailboxes, counted per account.</param>
/// <param name="PaymentsPerMonth">
/// Payment requests created per calendar month (UTC), test payments excluded.
/// </param>
/// <param name="BankFeed">Whether a bank account can be connected as evidence.</param>
public sealed record PlanLimits(int? Mailboxes, int? PaymentsPerMonth, bool BankFeed)
{
	public static PlanLimits Free { get; } = new(1, 20, false);

	public static PlanLimits Pro { get; } = new(3, null, true);

	/// <summary>A self-hosted deployment: nothing is counted.</summary>
	public static PlanLimits Unlimited { get; } = new(null, null, true);

	public static PlanLimits For(Plan plan) => plan == Plan.Pro ? Pro : Free;
}
