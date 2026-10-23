namespace StoCash.Application.Abstractions;

/// <summary>
/// Google's side of a read-only Gmail grant: where to send the owner to
/// consent, and the token endpoint calls that follow. Implemented in
/// StoCash.Identity next to Google sign-in, with the same client registration.
///
/// The scope is fixed at <c>gmail.readonly</c>, the narrowest one that can read
/// a message at all. IMAP over OAuth would need <c>https://mail.google.com/</c>,
/// which also allows deleting mail; the Gmail API does not.
/// </summary>
public interface IGmailAuthorization
{
	/// <summary>False when no Google client is configured: then the option is not offered.</summary>
	bool IsConfigured { get; }

	string BuildAuthorizationUrl(
		string state,
		string codeChallenge,
		string redirectUri,
		string? loginHint
	);

	/// <summary>Null when Google refuses the exchange or returns nothing usable.</summary>
	Task<GmailGrant?> ExchangeCodeAsync(
		string code,
		string codeVerifier,
		string redirectUri,
		CancellationToken cancellationToken = default
	);

	Task<GmailAccessToken> RefreshAccessTokenAsync(
		string refreshToken,
		CancellationToken cancellationToken = default
	);

	/// <summary>Best effort: a grant already revoked by the owner is not an error.</summary>
	Task RevokeAsync(string refreshToken, CancellationToken cancellationToken = default);
}

/// <param name="ReadOnlyGranted">
/// Whether the owner actually ticked the Gmail box. Google's consent screen
/// lets them grant sign-in scopes while unticking the mailbox one, and the
/// exchange still succeeds.
/// </param>
public sealed record GmailGrant(string AccountEmail, string RefreshToken, bool ReadOnlyGranted);

public enum GmailAccessTokenStatus
{
	Issued,

	/// <summary>The grant is gone — revoked, expired or the password changed. Definitive.</summary>
	Revoked,

	/// <summary>Google could not be reached or failed; says nothing about the grant.</summary>
	Unavailable,
}

public readonly record struct GmailAccessToken(GmailAccessTokenStatus Status, string? Value)
{
	public static GmailAccessToken Issued(string value) =>
		new(GmailAccessTokenStatus.Issued, value);

	public static readonly GmailAccessToken Revoked = new(GmailAccessTokenStatus.Revoked, null);

	public static readonly GmailAccessToken Unavailable = new(
		GmailAccessTokenStatus.Unavailable,
		null
	);
}
