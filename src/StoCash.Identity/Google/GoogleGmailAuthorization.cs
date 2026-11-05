using Microsoft.Extensions.Options;
using StoCash.Application.Abstractions;
using StoCash.Application.Configuration;
using StoCash.Domain.Identity;

namespace StoCash.Identity.Google;

/// <summary>
/// A read-only Gmail grant through Google's documented OAuth endpoints, with
/// the same client registration as sign-in and no Google SDK.
///
/// Offline access is what produces a refresh token, so the worker can read new
/// mail without the owner present; <c>prompt=consent</c> makes Google issue one
/// again on a reconnect, which it otherwise only does the first time.
/// </summary>
public sealed partial class GoogleGmailAuthorization(
	HttpClient httpClient,
	IOptions<OAuthOptions> options
) : IGmailAuthorization
{
	public const string ReadOnlyScope = "https://www.googleapis.com/auth/gmail.readonly";

	private const string AuthorizationEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";
	private const string TokenEndpoint = "https://oauth2.googleapis.com/token";
	private const string RevokeEndpoint = "https://oauth2.googleapis.com/revoke";

	private OAuthProviderCredentials Credentials => options.Value.Google;

	public bool IsConfigured => Credentials.IsConfigured;

	public string BuildAuthorizationUrl(
		string state,
		string codeChallenge,
		string redirectUri,
		string? loginHint
	) =>
		QueryString.Append(
			AuthorizationEndpoint,
			new Dictionary<string, string?>
			{
				["client_id"] = Credentials.ClientId,
				["redirect_uri"] = redirectUri,
				["response_type"] = "code",
				["scope"] = $"openid email {ReadOnlyScope}",
				["access_type"] = "offline",
				["prompt"] = "consent",
				["state"] = state,
				["code_challenge"] = codeChallenge,
				["code_challenge_method"] = Pkce.ChallengeMethod,
				["login_hint"] = loginHint,
			}
		);

	public async Task<GmailGrant?> ExchangeCodeAsync(
		string code,
		string codeVerifier,
		string redirectUri,
		CancellationToken cancellationToken = default
	)
	{
		var token = await PostAsync(
			new Dictionary<string, string>
			{
				["client_id"] = Credentials.ClientId,
				["client_secret"] = Credentials.ClientSecret,
				["code"] = code,
				["code_verifier"] = codeVerifier,
				["grant_type"] = "authorization_code",
				["redirect_uri"] = redirectUri,
			},
			cancellationToken
		);

		if (
			token is not { RefreshToken: { Length: > 0 } refreshToken, IdToken: { } idToken }
			|| GoogleAuthProvider.DecodePayload(idToken) is not { Email: { Length: > 0 } email }
		)
		{
			return null;
		}

		var granted = (token.Scope ?? string.Empty).Split(' ').Contains(ReadOnlyScope);
		return new GmailGrant(email, refreshToken, granted);
	}
}
