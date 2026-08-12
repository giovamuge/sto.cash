using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization.Metadata;
using StoCash.Identity.Json;

namespace StoCash.Identity.GitHub;

/// <summary>
/// The raw HTTP calls behind the GitHub adapter, split from the flow logic so
/// the decisions — which address to trust, what makes an identity usable —
/// can be read without the request plumbing in the way.
/// </summary>
public sealed partial class GitHubAuthProvider
{
	private async Task<string?> RequestAccessTokenAsync(
		string code,
		string codeVerifier,
		string redirectUri,
		CancellationToken cancellationToken
	)
	{
		using var request = new HttpRequestMessage(HttpMethod.Post, TokenEndpoint)
		{
			Content = new FormUrlEncodedContent(
				new Dictionary<string, string>
				{
					["client_id"] = Credentials.ClientId,
					["client_secret"] = Credentials.ClientSecret,
					["code"] = code,
					["code_verifier"] = codeVerifier,
					["redirect_uri"] = redirectUri,
				}
			),
		};

		// Without this GitHub answers form-encoded, not JSON.
		request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

		using var response = await httpClient.SendAsync(request, cancellationToken);
		if (!response.IsSuccessStatusCode)
		{
			return null;
		}

		var token = await response.Content.ReadFromJsonAsync(
			OAuthJsonContext.Default.GitHubTokenResponse,
			cancellationToken
		);

		return token?.AccessToken;
	}

	private async Task<T?> GetAsync<T>(
		string url,
		string accessToken,
		System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> typeInfo,
		CancellationToken cancellationToken
	)
	{
		using var request = new HttpRequestMessage(HttpMethod.Get, url);
		request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

		using var response = await httpClient.SendAsync(request, cancellationToken);

		return response.IsSuccessStatusCode
			? await response.Content.ReadFromJsonAsync(typeInfo, cancellationToken)
			: default;
	}
}
