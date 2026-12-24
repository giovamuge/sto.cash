namespace StoCash.Application.Banking;

/// <summary>What one bank sync run did, for its log line and exit code.</summary>
public sealed record BankSyncOutcome(
	int Read = 0,
	int Credits = 0,
	int Settled = 0,
	int Ended = 0,
	int Failed = 0,
	bool Configured = true
)
{
	public static BankSyncOutcome NotConfigured { get; } = new(Configured: false);

	public BankSyncOutcome Add(BankSyncOutcome other) =>
		this with
		{
			Read = Read + other.Read,
			Credits = Credits + other.Credits,
			Settled = Settled + other.Settled,
			Ended = Ended + other.Ended,
			Failed = Failed + other.Failed,
		};
}
