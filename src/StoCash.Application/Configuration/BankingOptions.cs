namespace StoCash.Application.Configuration;

/// <summary>
/// How the bank feed is read (Banking section). The Enable Banking
/// application itself — id and private key — is the adapter's
/// configuration (EnableBanking section, StoCash.Banking).
/// </summary>
public sealed class BankingOptions
{
	public const string SectionName = "Banking";

	/// <summary>How long a consent is asked for; a bank may allow less. PSD2's ceiling is 180 days.</summary>
	public int ConsentDays { get; set; } = 180;

	/// <summary>
	/// The least time between two reads of one account. PSD2 allows four
	/// unattended reads a day, so a schedule that runs more often skips.
	/// </summary>
	public TimeSpan MinSyncInterval { get; set; } = TimeSpan.FromHours(6);

	/// <summary>How far before the last read each read starts: banks book transfers late.</summary>
	public TimeSpan Lookback { get; set; } = TimeSpan.FromDays(5);

	/// <summary>How long the owner has at the bank's consent screen.</summary>
	public TimeSpan AuthorizationLifetime { get; set; } = TimeSpan.FromMinutes(15);
}
