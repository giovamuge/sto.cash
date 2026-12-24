namespace StoCash.Banking.Configuration;

/// <summary>
/// The Enable Banking application (EnableBanking section): its id, and the
/// RSA private key whose public half was uploaded to Enable Banking. With no
/// id the bank feed is not offered. The key is a secret: give it through the
/// environment (EnableBanking__PrivateKey, PEM text) or a file outside the
/// repository (EnableBanking__PrivateKeyPath), never in appsettings.
/// </summary>
public sealed class EnableBankingOptions
{
	public const string SectionName = "EnableBanking";

	public string ApplicationId { get; set; } = string.Empty;

	/// <summary>The PEM text of the key; wins over <see cref="PrivateKeyPath"/>.</summary>
	public string PrivateKey { get; set; } = string.Empty;

	public string PrivateKeyPath { get; set; } = string.Empty;

	public string ApiBase { get; set; } = "https://api.enablebanking.com";

	public bool IsConfigured =>
		ApplicationId.Length > 0 && (PrivateKey.Length > 0 || PrivateKeyPath.Length > 0);
}
