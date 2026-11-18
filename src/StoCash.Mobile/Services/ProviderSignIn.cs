using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;

namespace StoCash.Mobile.Services;

/// <summary>
/// Sign-in through Google, GitHub or Apple, in the system's authentication
/// sheet (ASWebAuthenticationSession, a Custom Tab), never an embedded web
/// view, which the providers refuse.
///
/// The sheet ends on a <c>stocash://auth</c> link carrying a one-time code.
/// On Android another app could claim that scheme and read it, so the code is
/// worthless alone: this app made a verifier before opening the sheet, sent
/// only its S256 challenge, and now trades code and verifier for the session
/// (RFC 8252 with RFC 7636).
/// </summary>
internal sealed class ProviderSignIn(StoCashApiClient api)
{
	private static readonly Uri Callback = new("stocash://auth");

	/// <summary>The session, or null when the person closed the sheet.</summary>
	public async Task<SignInResponse?> SignInAsync(string provider)
	{
		var verifier = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
		var challenge = Base64Url.EncodeToString(
			SHA256.HashData(Encoding.ASCII.GetBytes(verifier))
		);

		WebAuthenticatorResult result;
		try
		{
			result = await WebAuthenticator.Default.AuthenticateAsync(
				new WebAuthenticatorOptions
				{
					Url = api.ExternalSignInStartUrl(provider, challenge),
					CallbackUrl = Callback,
				}
			);
		}
		catch (TaskCanceledException)
		{
			return null;
		}

		return result.Properties.TryGetValue("code", out var code)
			? await api.ExchangeAppSignInAsync(code, verifier)
			: null;
	}
}
