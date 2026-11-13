namespace StoCash.Application.Housekeeping;

/// <summary>What one run removed or marked.</summary>
public sealed record HousekeepingOutcome(
	int PaymentsExpired,
	int SessionsRemoved,
	int SignInAttemptsRemoved,
	int VerificationLinksRemoved,
	int ResetLinksRemoved
);
