using System.Buffers.Text;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using StoCash.Application.Abstractions;
using StoCash.Application.Configuration;
using StoCash.Domain.Identity;
using StoCash.Identity.Json;

namespace StoCash.Identity.Google;

/// <summary>
/// Sign-in through Google, over plain OpenID Connect: no vendor SDK, no
/// Google API client, just the two documented HTTP endpoints.
///
/// The identity comes out of the id_token's payload, read without verifying
/// its signature. That is deliberate and permitted: the token arrives on this
/// process's own TLS connection to Google's token endpoint, authenticated with
/// the client secret, so there is no untrusted hop for a signature to protect
/// against (OpenID Connect Core §3.1.3.7). Skipping it removes JWKS fetching,
/// key rotation and an entire validation library that is not AOT-clean.
/// </summary>
public sealed class GoogleAuthProvider(HttpClient httpClient, IOptions<OAuthOptions> options)
	: IExternalAuthProvider
{
	private const string AuthorizationEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";
	private const string TokenEndpoint = "https://oauth2.googleapis.com/token";

	public AuthProvider Provider => AuthProvider.Google;

	private OAuthProviderCredentials Credentials => options.Value.Google;

	public string BuildAuthorizationUrl(string state, string codeChallenge, string redirectUri)
	{
		var query = new Dictionary<string, string?>
		{
			["client_id"] = Credentials.ClientId,
			["redirect_uri"] = redirectUri,
			["response_type"] = "code",
			["scope"] = "openid email profile",
			["state"] = state,
			["code_challenge"] = codeChallenge,
			["code_challenge_method"] = Pkce.ChallengeMethod,
		};

		return QueryString.Append(AuthorizationEndpoint, query);
	}

	public async Task<ExternalIdentity?> ExchangeCodeAsync(
		string code,
		string codeVerifier,
		string redirectUri,
		CancellationToken cancellationToken = default
	)
	{
		using var content = new FormUrlEncodedContent(
			new Dictionary<string, string>
			{
				["client_id"] = Credentials.ClientId,
				["client_secret"] = Credentials.ClientSecret,
				["code"] = code,
				["code_verifier"] = codeVerifier,
				["grant_type"] = "authorization_code",
				["redirect_uri"] = redirectUri,
			}
		);

		using var response = await httpClient.PostAsync(TokenEndpoint, content, cancellationToken);
		if (!response.IsSuccessStatusCode)
		{
			return null;
		}

		var token = await response.Content.ReadFromJsonAsync(
			OAuthJsonContext.Default.GoogleTokenResponse,
			cancellationToken
		);

		return token?.IdToken is { } idToken ? ReadIdentity(idToken) : null;
	}

	private static ExternalIdentity? ReadIdentity(string idToken)
	{
		var payload = DecodePayload(idToken);
		if (payload?.Sub is not { Length: > 0 } subject)
		{
			return null;
		}

		if (payload.Email is not { Length: > 0 } email)
		{
			return null;
		}

		return new ExternalIdentity(
			AuthProvider.Google,
			subject,
			email,
			payload.EmailVerified,
			payload.Name
		);
	}

	/// <summary>
	/// Takes the middle segment of the JWT and decodes it. Base64url without
	/// padding is what the spec mandates, which is exactly what
	/// <see cref="Base64Url"/> expects.
	/// </summary>
	internal static GoogleIdTokenPayload? DecodePayload(string idToken)
	{
		var segments = idToken.Split('.');
		if (segments.Length != 3)
		{
			return null;
		}

		try
		{
			var payload = Base64Url.DecodeFromChars(segments[1]);
			return JsonSerializer.Deserialize(
				payload,
				OAuthJsonContext.Default.GoogleIdTokenPayload
			);
		}
		catch (Exception ex) when (ex is FormatException or JsonException)
		{
			return null;
		}
	}
}
