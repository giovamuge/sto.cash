namespace StoCash.Application.Configuration;

/// <summary>How a Cloud account moves to Pro; nothing here applies to a self-hosted deployment.</summary>
public sealed class PlanOptions
{
	public const string SectionName = "Plans";

	/// <summary>
	/// Where an account on Free is sent to pay for Pro: the operator's own
	/// payment-code link (sto.cash/{slug}/{code}), whose page shows the price,
	/// the IBAN and the reference. Null hides the upgrade link.
	/// </summary>
	public string? UpgradeUrl { get; set; }
}
