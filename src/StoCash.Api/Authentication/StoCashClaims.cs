namespace StoCash.Api.Authentication;

/// <summary>
/// Claim types StoCash issues itself, beyond the standard ones. Namespaced so
/// they cannot collide with a claim arriving from an external provider.
/// </summary>
public static class StoCashClaims
{
	public const string EmailVerified = "stocash:email_verified";

	/// <summary>Session or ApiKey — which credential proved this identity.</summary>
	public const string CredentialKind = "stocash:credential_kind";

	public const string ApiClientId = "stocash:api_client_id";

	/// <summary>
	/// One claim per granted scope. Absent entirely on an unrestricted
	/// credential, which is every session and any key issued without scopes.
	/// </summary>
	public const string Scope = "stocash:scope";

	/// <summary>Present, as "true", on a test-mode API key only.</summary>
	public const string TestMode = "stocash:test_mode";
}
