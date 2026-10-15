namespace StoCash.Application.Configuration;

/// <summary>
/// Apple Wallet passes for payout accounts. A pass is signed with a Pass Type
/// ID certificate issued to the operator's Apple Developer account; none of it
/// is ever committed — it comes from the environment. Unset, passes are simply
/// not offered (<see cref="IsConfigured"/>), and the app shows no Wallet button.
/// </summary>
public sealed class WalletOptions
{
	public const string SectionName = "Wallet";

	/// <summary>The Pass Type ID, e.g. "pass.cash.sto.account".</summary>
	public string PassTypeIdentifier { get; set; } = "";

	/// <summary>The Apple Developer team the Pass Type ID belongs to.</summary>
	public string TeamIdentifier { get; set; } = "";

	public string OrganizationName { get; set; } = "sto.cash";

	/// <summary>Base64 of the Pass Type ID certificate with its private key (.p12).</summary>
	public string CertificateBase64 { get; set; } = "";

	public string CertificatePassword { get; set; } = "";

	/// <summary>Base64 of Apple's WWDR intermediate certificate (.cer), included in the signature.</summary>
	public string AppleWwdrCertificateBase64 { get; set; } = "";

	public bool IsConfigured =>
		PassTypeIdentifier.Length > 0
		&& TeamIdentifier.Length > 0
		&& CertificateBase64.Length > 0
		&& AppleWwdrCertificateBase64.Length > 0;
}
