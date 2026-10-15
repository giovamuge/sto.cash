using StoCash.Application.Abstractions;

namespace StoCash.TestSupport;

/// <summary>Google's side of a Gmail grant, scripted: what it answers, and what it was asked.</summary>
public sealed class FakeGmailAuthorization : IGmailAuthorization
{
	public bool IsConfigured { get; set; } = true;

	/// <summary>What the next code exchange returns; null is Google refusing it.</summary>
	public GmailGrant? Grant { get; set; } = new("Anna@Gmail.com", "refresh-token-1", true);

	public string? LastState { get; private set; }

	public string? LastLoginHint { get; private set; }

	public List<string> Revoked { get; } = [];

	public string BuildAuthorizationUrl(
		string state,
		string codeChallenge,
		string redirectUri,
		string? loginHint
	)
	{
		LastState = state;
		LastLoginHint = loginHint;
		return $"https://accounts.google.test/consent?state={state}";
	}

	public Task<GmailGrant?> ExchangeCodeAsync(
		string code,
		string codeVerifier,
		string redirectUri,
		CancellationToken cancellationToken = default
	) => Task.FromResult(Grant);

	/// <summary>What the next token refresh answers.</summary>
	public GmailAccessToken AccessToken { get; set; } = GmailAccessToken.Issued("access-token");

	public Task<GmailAccessToken> RefreshAccessTokenAsync(
		string refreshToken,
		CancellationToken cancellationToken = default
	) => Task.FromResult(AccessToken);

	public Task RevokeAsync(string refreshToken, CancellationToken cancellationToken = default)
	{
		Revoked.Add(refreshToken);
		return Task.CompletedTask;
	}
}
