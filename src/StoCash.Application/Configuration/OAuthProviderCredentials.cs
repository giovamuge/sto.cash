namespace StoCash.Application.Configuration;

/// <summary>
/// One provider's client registration. Secrets arrive from environment
/// variables or the gitignored .env, never from a committed file.
/// </summary>
public sealed class OAuthProviderCredentials
{
	public string ClientId { get; set; } = string.Empty;

	public string ClientSecret { get; set; } = string.Empty;

	/// <summary>
	/// A provider with no credentials configured is simply not offered, so a
	/// deployment that only wants Google does not have to disable GitHub
	/// explicitly — leaving it unconfigured is the same statement.
	/// </summary>
	public bool IsConfigured =>
		!string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret);
}
