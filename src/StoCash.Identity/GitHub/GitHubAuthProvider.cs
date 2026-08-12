using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using StoCash.Application.Abstractions;
using StoCash.Application.Configuration;
using StoCash.Domain.Identity;
using StoCash.Identity.Json;

namespace StoCash.Identity.GitHub;

/// <summary>
/// Sign-in through GitHub. Unlike Google this is plain OAuth 2.0, not OpenID
/// Connect: there is no id_token, so the identity has to be fetched from the
/// REST API afterwards.
///
/// Two consequences worth knowing. GitHub does not implement PKCE for OAuth
/// Apps — the challenge is sent anyway and simply ignored, so the flow stays
/// uniform here while the actual protection on this provider is the client
/// secret alone. And <c>/user</c> reports a null address whenever the account
/// keeps it private, which is common, so <c>/user/emails</c> is always
/// consulted: it is also the only source that says whether an address is
/// verified.
/// </summary>
public sealed partial class GitHubAuthProvider(
	HttpClient httpClient,
	IOptions<OAuthOptions> options
) : IExternalAuthProvider
{
	private const string AuthorizationEndpoint = "https://github.com/login/oauth/authorize";
	private const string TokenEndpoint = "https://github.com/login/oauth/access_token";
	private const string UserEndpoint = "https://api.github.com/user";
	private const string EmailsEndpoint = "https://api.github.com/user/emails";

	public AuthProvider Provider => AuthProvider.GitHub;

	private OAuthProviderCredentials Credentials => options.Value.GitHub;

	public string BuildAuthorizationUrl(string state, string codeChallenge, string redirectUri)
	{
		var query = new Dictionary<string, string?>
		{
			["client_id"] = Credentials.ClientId,
			["redirect_uri"] = redirectUri,
			["scope"] = "read:user user:email",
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
		var accessToken = await RequestAccessTokenAsync(
			code,
			codeVerifier,
			redirectUri,
			cancellationToken
		);

		if (accessToken is null)
		{
			return null;
		}

		var user = await GetAsync(
			UserEndpoint,
			accessToken,
			OAuthJsonContext.Default.GitHubUserResponse,
			cancellationToken
		);

		if (user?.Id is not > 0)
		{
			return null;
		}

		var emails = await GetAsync(
			EmailsEndpoint,
			accessToken,
			OAuthJsonContext.Default.GitHubEmailResponseArray,
			cancellationToken
		);

		var (address, verified) = ChooseEmail(emails, user.Email);
		if (address is null)
		{
			return null;
		}

		return new ExternalIdentity(
			AuthProvider.GitHub,
			user.Id.ToString(),
			address,
			verified,
			user.Name ?? user.Login
		);
	}

	/// <summary>
	/// Prefers the primary verified address, then any verified one, then falls
	/// back to an unverified address — flagged as such, so the caller can open
	/// a new account with it but never claim an existing one.
	///
	/// The unverified fallback has to consider the address list and not just
	/// the profile: GitHub reports a null profile address whenever the account
	/// keeps it private, which is the default, so stopping there would leave
	/// those users unable to sign in with nothing to tell them why.
	/// </summary>
	private static (string? Address, bool Verified) ChooseEmail(
		GitHubEmailResponse[]? emails,
		string? profileAddress
	)
	{
		if (emails is not null)
		{
			var primary = Array.Find(emails, email => email.Primary && email.Verified);
			if (primary?.Email is { Length: > 0 })
			{
				return (primary.Email, true);
			}

			var anyVerified = Array.Find(emails, email => email.Verified);
			if (anyVerified?.Email is { Length: > 0 })
			{
				return (anyVerified.Email, true);
			}

			var unverifiedPrimary = Array.Find(emails, email => email.Primary);
			if (unverifiedPrimary?.Email is { Length: > 0 })
			{
				return (unverifiedPrimary.Email, false);
			}
		}

		return (profileAddress, false);
	}
}
