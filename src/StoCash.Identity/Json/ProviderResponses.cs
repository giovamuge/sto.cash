namespace StoCash.Identity.Json;

/// <summary>What Google's token endpoint returns for an authorization code.</summary>
internal sealed class GoogleTokenResponse
{
	public string? AccessToken { get; set; }

	/// <summary>
	/// The OIDC identity token. It is read but not signature-verified: it
	/// arrives on StoCash's own TLS connection to the token endpoint, which
	/// OpenID Connect Core §3.1.3.7 accepts as sufficient for the code flow.
	/// That is what keeps JWKS fetching, key rotation and an RSA validation
	/// stack out of this assembly entirely.
	/// </summary>
	public string? IdToken { get; set; }

	/// <summary>Only on a Gmail grant: sign-in never asks for offline access.</summary>
	public string? RefreshToken { get; set; }

	/// <summary>Space-separated scopes actually granted, which may be fewer than asked.</summary>
	public string? Scope { get; set; }

	/// <summary><c>invalid_grant</c> when a refresh token has been revoked or expired.</summary>
	public string? Error { get; set; }
}

/// <summary>The claims StoCash reads out of Google's identity token.</summary>
internal sealed class GoogleIdTokenPayload
{
	public string? Sub { get; set; }

	public string? Email { get; set; }

	public bool EmailVerified { get; set; }

	public string? Name { get; set; }
}

internal sealed class GitHubTokenResponse
{
	public string? AccessToken { get; set; }
}

internal sealed class GitHubUserResponse
{
	public long Id { get; set; }

	public string? Login { get; set; }

	public string? Name { get; set; }

	/// <summary>
	/// Null whenever the user keeps their address private, which is why the
	/// adapter always asks /user/emails as well.
	/// </summary>
	public string? Email { get; set; }
}

internal sealed class GitHubEmailResponse
{
	public string? Email { get; set; }

	public bool Primary { get; set; }

	public bool Verified { get; set; }
}
