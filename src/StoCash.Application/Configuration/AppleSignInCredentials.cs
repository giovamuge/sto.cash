namespace StoCash.Application.Configuration;

/// <summary>
/// Sign in with Apple. Unlike Google and GitHub there is no static client
/// secret: StoCash signs a short-lived one itself with the key Apple issued
/// (a .p8 file), identified by the team and key ids. Any value missing leaves
/// Apple unconfigured, and so not offered.
/// </summary>
public sealed class AppleSignInCredentials
{
	/// <summary>The Services ID (e.g. <c>cash.sto.signin</c>), not the app's bundle id.</summary>
	public string ClientId { get; set; } = string.Empty;

	public string TeamId { get; set; } = string.Empty;

	public string KeyId { get; set; } = string.Empty;

	/// <summary>
	/// The .p8 key: the whole PEM, or only its base64 body on one line, which
	/// is what fits an environment variable. A secret: environment or .env only.
	/// </summary>
	public string PrivateKey { get; set; } = string.Empty;

	public bool IsConfigured =>
		!string.IsNullOrWhiteSpace(ClientId)
		&& !string.IsNullOrWhiteSpace(TeamId)
		&& !string.IsNullOrWhiteSpace(KeyId)
		&& !string.IsNullOrWhiteSpace(PrivateKey);
}
