namespace StoCash.Application.Banking;

public enum BankConnectStatus
{
	Connected,
	InvalidState,
	Rejected,
	Declined,
	NotConfigured,
}

/// <param name="Accounts">How many accounts the consent covered.</param>
public sealed record BankConnectOutcome(
	BankConnectStatus Status,
	string? ReturnUrl = null,
	int Accounts = 0
);
