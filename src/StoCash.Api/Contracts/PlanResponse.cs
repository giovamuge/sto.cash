using StoCash.Application.Plans;

namespace StoCash.Api.Contracts;

/// <param name="Plan">free · pro, or null on a self-hosted deployment, where nothing is counted.</param>
/// <param name="ProUntil">When Pro ends; null when the account was never on Pro.</param>
/// <param name="Limits">Each null where there is no limit.</param>
/// <param name="Usage">What counts against the limits right now.</param>
/// <param name="UpgradeUrl">Where to pay for Pro; null when this deployment offers no upgrade.</param>
public sealed record PlanResponse(
	string? Plan,
	DateTimeOffset? ProUntil,
	PlanLimitsResponse Limits,
	PlanUsageResponse Usage,
	string? UpgradeUrl
)
{
	public static PlanResponse FromApplication(PlanStatus status) =>
		new(
			status.Plan?.ToString().ToLowerInvariant(),
			status.ProUntil,
			new PlanLimitsResponse(
				status.Limits.Mailboxes,
				status.Limits.PaymentsPerMonth,
				status.Limits.BankFeed
			),
			new PlanUsageResponse(status.Mailboxes, status.PaymentsThisMonth),
			status.UpgradeUrl
		);
}

/// <param name="PaymentsPerMonth">Live payment requests per calendar month (UTC); test payments are not counted.</param>
public sealed record PlanLimitsResponse(int? Mailboxes, int? PaymentsPerMonth, bool BankFeed);

/// <param name="PaymentsThisMonth">Live payment requests created since the 1st of this month (UTC).</param>
public sealed record PlanUsageResponse(int Mailboxes, int PaymentsThisMonth);
