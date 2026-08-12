namespace StoCash.Application.Identity;

/// <param name="AuthorizationUrl">
/// Where to redirect the user, present only when the provider is available.
/// </param>
public sealed record OAuthStartOutcome(ExternalSignInResult Result, string? AuthorizationUrl)
{
	public static OAuthStartOutcome Redirect(string authorizationUrl) =>
		new(ExternalSignInResult.Success, authorizationUrl);

	public static OAuthStartOutcome Unavailable() =>
		new(ExternalSignInResult.ProviderUnavailable, null);
}
