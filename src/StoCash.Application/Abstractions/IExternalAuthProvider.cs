using StoCash.Domain.Identity;

namespace StoCash.Application.Abstractions;

/// <summary>
/// One external identity provider StoCash can sign a user in through.
/// Implemented per provider in StoCash.Identity.
///
/// The port covers only the two halves of the authorization-code flow that
/// differ between providers: where to send the user, and how to turn the code
/// they come back with into a normalized identity. Everything else — the
/// state, the PKCE pair, the single-use rule, what to do with the resulting
/// identity — is provider-independent and stays in the application layer.
/// </summary>
public interface IExternalAuthProvider
{
	AuthProvider Provider { get; }

	/// <summary>
	/// The provider's authorization URL to redirect the user to.
	/// </summary>
	string BuildAuthorizationUrl(string state, string codeChallenge, string redirectUri);

	/// <summary>
	/// Exchanges an authorization code for the user's identity, sending the
	/// PKCE verifier so an intercepted code cannot be redeemed by anyone else.
	///
	/// Returns null when the provider refuses the exchange or gives back
	/// nothing usable — a failed sign-in is a routine outcome, not a fault.
	/// </summary>
	Task<ExternalIdentity?> ExchangeCodeAsync(
		string code,
		string codeVerifier,
		string redirectUri,
		CancellationToken cancellationToken = default
	);
}
