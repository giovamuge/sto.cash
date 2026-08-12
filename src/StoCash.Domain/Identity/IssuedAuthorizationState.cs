namespace StoCash.Domain.Identity;

/// <summary>
/// A freshly started external sign-in: the record to persist, plus the two
/// values that go out on the authorization redirect.
/// </summary>
/// <param name="State">The record to persist.</param>
/// <param name="StateToken">
/// Clear-text state, sent to the provider and echoed back on the callback.
/// Only its digest is stored.
/// </param>
/// <param name="CodeChallenge">The PKCE challenge for the redirect.</param>
public readonly record struct IssuedAuthorizationState(
	OAuthAuthorizationState State,
	string StateToken,
	string CodeChallenge
);
