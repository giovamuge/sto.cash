using System.Web;
using Microsoft.Extensions.Options;

namespace StoCash.Identity.Tests;

/// <summary>
/// The redirect that starts a sign-in. Everything here ends up in a URL the
/// user's browser follows, so escaping and the PKCE parameters are worth
/// pinning.
/// </summary>
public class AuthorizationUrlTests
{
	private const string RedirectUri = "https://sto.cash/auth/google/callback";

	private static IOptions<OAuthOptions> Configured() =>
		Microsoft.Extensions.Options.Options.Create(
			new OAuthOptions
			{
				Google = new OAuthProviderCredentials
				{
					ClientId = "google-client",
					ClientSecret = "google-secret",
				},
				GitHub = new OAuthProviderCredentials
				{
					ClientId = "github-client",
					ClientSecret = "github-secret",
				},
			}
		);

	private static Dictionary<string, string> Parse(string url)
	{
		var query = HttpUtility.ParseQueryString(new Uri(url).Query);
		return query
			.AllKeys.Where(key => key is not null)
			.ToDictionary(key => key!, key => query[key]!);
	}

	[Fact]
	public void Google_RequestsAnAuthorizationCodeWithPkce()
	{
		var provider = new GoogleAuthProvider(new HttpClient(), Configured());

		var url = provider.BuildAuthorizationUrl("oa_STATE", "CHALLENGE", RedirectUri);
		var query = Parse(url);

		Assert.StartsWith(
			"https://accounts.google.com/o/oauth2/v2/auth?",
			url,
			StringComparison.Ordinal
		);
		Assert.Equal("google-client", query["client_id"]);
		Assert.Equal("code", query["response_type"]);
		Assert.Equal(RedirectUri, query["redirect_uri"]);
		Assert.Equal("oa_STATE", query["state"]);
		Assert.Equal("CHALLENGE", query["code_challenge"]);
		Assert.Equal("S256", query["code_challenge_method"]);
	}

	/// <summary>
	/// Without openid and email in the scope Google returns no id_token, and
	/// the adapter has nowhere else to read the identity from.
	/// </summary>
	[Fact]
	public void Google_AsksForTheScopesTheIdentityDependsOn()
	{
		var provider = new GoogleAuthProvider(new HttpClient(), Configured());

		var query = Parse(provider.BuildAuthorizationUrl("oa_STATE", "CHALLENGE", RedirectUri));

		Assert.Contains("openid", query["scope"], StringComparison.Ordinal);
		Assert.Contains("email", query["scope"], StringComparison.Ordinal);
	}

	/// <summary>
	/// GitHub's addresses are private by default, so user:email is what makes
	/// /user/emails readable at all.
	/// </summary>
	[Fact]
	public void GitHub_AsksForTheEmailScope()
	{
		var provider = new GitHubAuthProvider(new HttpClient(), Configured());

		var url = provider.BuildAuthorizationUrl("oa_STATE", "CHALLENGE", RedirectUri);
		var query = Parse(url);

		Assert.StartsWith(
			"https://github.com/login/oauth/authorize?",
			url,
			StringComparison.Ordinal
		);
		Assert.Equal("github-client", query["client_id"]);
		Assert.Contains("user:email", query["scope"], StringComparison.Ordinal);
	}

	/// <summary>
	/// A redirect URI carries a colon, slashes and often a query, so it has to
	/// survive being escaped into another URL intact.
	/// </summary>
	[Fact]
	public void TheRedirectUriIsEscapedAndComesBackUnchanged()
	{
		var provider = new GoogleAuthProvider(new HttpClient(), Configured());
		const string Tricky = "https://sto.cash/auth/google/callback?tenant=a&b=c";

		var url = provider.BuildAuthorizationUrl("oa_STATE", "CHALLENGE", Tricky);

		Assert.DoesNotContain("callback?tenant", url, StringComparison.Ordinal);
		Assert.Equal(Tricky, Parse(url)["redirect_uri"]);
	}
}
