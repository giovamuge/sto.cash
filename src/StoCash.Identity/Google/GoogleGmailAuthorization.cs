using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using StoCash.Application.Abstractions;
using StoCash.Application.Configuration;
using StoCash.Domain.Identity;
using StoCash.Identity.Json;

namespace StoCash.Identity.Google;

/// <summary>
/// A read-only Gmail grant through Google's documented OAuth endpoints, with
/// the same client registration as sign-in and no Google SDK.
///
/// Offline access is what produces a refresh token, so the worker can read new
/// mail without the owner present; <c>prompt=consent</c> makes Google issue one
/// again on a reconnect, which it otherwise only does the first time.
/// </summary>
public sealed class GoogleGmailAuthorization(HttpClient httpClient, IOptions<OAuthOptions> options)
	: IGmailAuthorization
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

	public async Task<GmailAccessToken> RefreshAccessTokenAsync(
		string refreshToken,
		CancellationToken cancellationToken = default
	)
	{
		try
		{
			using var content = Form(
				new Dictionary<string, string>
				{
					["client_id"] = Credentials.ClientId,
					["client_secret"] = Credentials.ClientSecret,
					["refresh_token"] = refreshToken,
					["grant_type"] = "refresh_token",
				}
			);
			using var response = await httpClient.PostAsync(
				TokenEndpoint,
				content,
				cancellationToken
			);
			var token = await response.Content.ReadFromJsonAsync(
				OAuthJsonContext.Default.GoogleTokenResponse,
				cancellationToken
			);

			if (response.IsSuccessStatusCode && token?.AccessToken is { Length: > 0 } access)
			{
				return GmailAccessToken.Issued(access);
			}

			// invalid_grant is Google's one definitive answer: the owner
			// revoked access, changed their password, or the grant expired.
			return token?.Error == "invalid_grant"
				? GmailAccessToken.Revoked
				: GmailAccessToken.Unavailable;
		}
		// A timeout is Google being unavailable; the caller stopping the run is
		// not, and must stop it.
		catch (Exception ex)
			when (ex is HttpRequestException
				|| (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested)
			)
		{
			return GmailAccessToken.Unavailable;
		}
	}

	public async Task RevokeAsync(
		string refreshToken,
		CancellationToken cancellationToken = default
	)
	{
		try
		{
			using var content = Form(new Dictionary<string, string> { ["token"] = refreshToken });
			using var _ = await httpClient.PostAsync(RevokeEndpoint, content, cancellationToken);
		}
		catch (Exception ex)
			when (ex is HttpRequestException
				|| (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested)
			)
		{
			// Best effort: the grant is deleted here regardless.
		}
	}

	private async Task<GoogleTokenResponse?> PostAsync(
		Dictionary<string, string> fields,
		CancellationToken cancellationToken
	)
	{
		using var content = Form(fields);
		using var response = await httpClient.PostAsync(TokenEndpoint, content, cancellationToken);
		return response.IsSuccessStatusCode
			? await response.Content.ReadFromJsonAsync(
				OAuthJsonContext.Default.GoogleTokenResponse,
				cancellationToken
			)
			: null;
	}

	private static FormUrlEncodedContent Form(Dictionary<string, string> fields) => new(fields);
}
