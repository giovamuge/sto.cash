using StoCash.Domain.Plans;

namespace StoCash.Application.Plans;

/// <summary>An account's plan, its limits and how much of them it has used.</summary>
/// <param name="Plan">Null on a self-hosted deployment, where nothing is counted.</param>
/// <param name="ProUntil">When Pro ends; null when the account was never on Pro.</param>
/// <param name="PaymentsThisMonth">Live payment requests created since the start of this month (UTC).</param>
/// <param name="UpgradeUrl">Where to pay for Pro, when the operator offers it.</param>
public sealed record PlanStatus(
	Plan? Plan,
	DateTimeOffset? ProUntil,
	PlanLimits Limits,
	int Mailboxes,
	int PaymentsThisMonth,
	string? UpgradeUrl
);
