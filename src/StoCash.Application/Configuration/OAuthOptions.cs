namespace StoCash.Application.Configuration;

public sealed class OAuthOptions
{
	public const string SectionName = "OAuth";

	/// <summary>
	/// Origin the provider redirects back to. It must be the address the
	/// provider was configured with, which is not something the application
	/// can infer from an inbound request behind a proxy — and a mismatch is
	/// rejected by the provider, by design.
	/// </summary>
	public string RedirectBaseUrl { get; set; } = "https://sto.cash";

	/// <summary>
	/// How long a started sign-in stays redeemable. Short on purpose: the
	/// window only has to cover a human consenting on the provider's page.
	/// </summary>
	public TimeSpan AuthorizationLifetime { get; set; } = TimeSpan.FromMinutes(10);

	public OAuthProviderCredentials Google { get; set; } = new();

	public OAuthProviderCredentials GitHub { get; set; } = new();

	public AppleSignInCredentials Apple { get; set; } = new();
}
