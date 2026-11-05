using System.Net.Http.Json;
using StoCash.Application.Abstractions;
using StoCash.Identity.Json;

namespace StoCash.Identity.Google;

// Refresh, revoke and the token endpoint plumbing.
public sealed partial class GoogleGmailAuthorization
{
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
		catch (Exception ex) when (IsGoogleUnavailable(ex, cancellationToken))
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
		catch (Exception ex) when (IsGoogleUnavailable(ex, cancellationToken))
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

	/// <summary>
	/// A timeout is Google being unavailable; the caller stopping the run is
	/// not, and must stop it.
	/// </summary>
	private static bool IsGoogleUnavailable(Exception ex, CancellationToken cancellationToken) =>
		ex is HttpRequestException
		|| (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested);
}
