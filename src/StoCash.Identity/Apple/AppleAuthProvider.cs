using System.Buffers.Text;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using StoCash.Application.Abstractions;
using StoCash.Application.Configuration;
using StoCash.Domain.Identity;
using StoCash.Identity.Json;

namespace StoCash.Identity.Apple;

/// <summary>
/// Sign in with Apple over its OpenID Connect endpoints, like Google: no SDK.
///
/// Three differences from Google, all Apple's. Asking for the email makes
/// Apple return with a form POST (<c>response_mode=form_post</c>), so the web
/// callback accepts POST. The client secret is a JWT signed per exchange
/// (<see cref="AppleClientSecret"/>). And Apple documents no PKCE, so the
/// challenge is not sent: the code is bound to that signed secret and the
/// single-use state instead.
///
/// The identity token comes from StoCash's own TLS connection to the token
/// endpoint, so, as for Google, its signature is not checked (OpenID Connect
/// Core §3.1.3.7); issuer, audience and expiry are.
///
/// Apple sends the person's name only once, on the first consent, outside the
/// token; it is not read, and the account starts from the email address.
/// </summary>
public sealed class AppleAuthProvider(
	HttpClient httpClient,
	IOptions<OAuthOptions> options,
	TimeProvider timeProvider
) : IExternalAuthProvider
{
	private const string AuthorizationEndpoint = "https://appleid.apple.com/auth/authorize";
	private const string TokenEndpoint = "https://appleid.apple.com/auth/token";

	public AuthProvider Provider => AuthProvider.Apple;

	private AppleSignInCredentials Credentials => options.Value.Apple;

	public string BuildAuthorizationUrl(string state, string codeChallenge, string redirectUri)
	{
		var query = new Dictionary<string, string?>
		{
			["client_id"] = Credentials.ClientId,
			["redirect_uri"] = redirectUri,
			["response_type"] = "code",
			["response_mode"] = "form_post",
			["scope"] = "name email",
			["state"] = state,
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
		var now = timeProvider.GetUtcNow();
		using var content = new FormUrlEncodedContent(
			new Dictionary<string, string>
			{
				["client_id"] = Credentials.ClientId,
				["client_secret"] = AppleClientSecret.Create(Credentials, now),
				["code"] = code,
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

		return token?.IdToken is { } idToken ? ReadIdentity(idToken, now) : null;
	}

	private ExternalIdentity? ReadIdentity(string idToken, DateTimeOffset now)
	{
		var payload = DecodePayload(idToken);
		if (
			payload is null
			|| payload.Iss != AppleClientSecret.Audience
			|| payload.Aud != Credentials.ClientId
			|| payload.Exp <= now.ToUnixTimeSeconds()
			|| payload.Sub is not { Length: > 0 } subject
			|| payload.Email is not { Length: > 0 } email
		)
		{
			return null;
		}

		return new ExternalIdentity(
			AuthProvider.Apple,
			subject,
			email,
			payload.IsEmailVerified,
			null
		);
	}

	internal static AppleIdTokenPayload? DecodePayload(string idToken)
	{
		var segments = idToken.Split('.');
		if (segments.Length != 3)
		{
			return null;
		}

		try
		{
			return JsonSerializer.Deserialize(
				Base64Url.DecodeFromChars(segments[1]),
				OAuthJsonContext.Default.AppleIdTokenPayload
			);
		}
		catch (Exception ex) when (ex is FormatException or JsonException)
		{
			return null;
		}
	}
}
