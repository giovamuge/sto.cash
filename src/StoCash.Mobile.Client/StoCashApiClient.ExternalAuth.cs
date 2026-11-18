using System.Net.Http.Json;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Json;

namespace StoCash.Mobile.Client;

/// <summary>
/// Sign-in through Google, GitHub or Apple. The provider's pages open in the
/// system's authentication sheet at <see cref="ExternalSignInStartUrl"/>; the
/// sheet returns a one-time code, collected here with the app's verifier.
/// </summary>
public sealed partial class StoCashApiClient
{
	/// <summary>The providers this deployment offers, as route slugs ("google", "github", "apple").</summary>
	public async Task<IReadOnlyList<string>> ListAuthProvidersAsync(
		CancellationToken cancellationToken = default
	)
	{
		var response = await SendAsync(
				HttpMethod.Get,
				"/auth/providers",
				null,
				authenticated: false,
				cancellationToken
			)
			.ConfigureAwait(false);

		return await ReadAsync(
				response,
				StoCashJsonContext.Default.IReadOnlyListString,
				cancellationToken
			)
			.ConfigureAwait(false);
	}

	/// <summary>Where the sheet opens: the API's start route, which redirects to the provider.</summary>
	public Uri ExternalSignInStartUrl(string provider, string challenge) =>
		new(
			http.BaseAddress!,
			$"/auth/{Uri.EscapeDataString(provider)}/start?appChallenge={Uri.EscapeDataString(challenge)}"
		);

	public async Task<SignInResponse> ExchangeAppSignInAsync(
		string code,
		string verifier,
		CancellationToken cancellationToken = default
	)
	{
		var response = await SendAsync(
				HttpMethod.Post,
				"/auth/app/exchange",
				JsonContent.Create(
					new AppSignInExchangeRequest(code, verifier),
					StoCashJsonContext.Default.AppSignInExchangeRequest
				),
				authenticated: false,
				cancellationToken
			)
			.ConfigureAwait(false);

		return await ReadAsync(
				response,
				StoCashJsonContext.Default.SignInResponse,
				cancellationToken
			)
			.ConfigureAwait(false);
	}
}
