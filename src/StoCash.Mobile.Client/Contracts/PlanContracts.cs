namespace StoCash.Mobile.Client.Contracts;

/// <param name="Plan">free · pro, or null on a self-hosted server, where nothing is counted.</param>
/// <param name="UpgradeUrl">Where to pay for Pro, when the operator offers it.</param>
public sealed record PlanResponse(
	string? Plan,
	DateTimeOffset? ProUntil,
	PlanLimitsResponse Limits,
	PlanUsageResponse Usage,
	string? UpgradeUrl
);

/// <summary>Each null where there is no limit.</summary>
public sealed record PlanLimitsResponse(int? Mailboxes, int? PaymentsPerMonth, bool BankFeed);

public sealed record PlanUsageResponse(int Mailboxes, int PaymentsThisMonth);
