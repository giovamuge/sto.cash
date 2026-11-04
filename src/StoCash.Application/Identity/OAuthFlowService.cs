using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Domain.Identity;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Application.Identity;

/// <summary>
/// Drives the authorization-code flow: hand the user off to a provider, then
/// turn the code they come back with into a session.
///
/// Everything provider-independent lives here — the single-use state, the PKCE
/// pair, the replay refusal — so an adapter only has to know its own URLs and
/// response shapes.
/// </summary>
public sealed class OAuthFlowService(
	ExternalAuthProviderRegistry registry,
	OAuthAuthorizationStateStore states,
	ExternalSignInService signInService,
	TimeProvider timeProvider,
	IOptions<OAuthOptions> options
)
{
	public async Task<OAuthStartOutcome> StartAsync(
		AuthProvider provider,
		string? returnUrl,
		CancellationToken cancellationToken = default
	)
	{
		if (!registry.TryGet(provider, out var adapter))
		{
			return OAuthStartOutcome.Unavailable();
		}

		var issued = OAuthAuthorizationState.Issue(
			provider,
			SafeReturnUrl(returnUrl),
			timeProvider.GetUtcNow(),
			options.Value.AuthorizationLifetime
		);

		await states.AddAsync(issued.State, cancellationToken);

		var url = adapter.BuildAuthorizationUrl(
			issued.StateToken,
			issued.CodeChallenge,
			RedirectUriFor(provider)
		);

		return OAuthStartOutcome.Redirect(url);
	}

	public async Task<ExternalSignInOutcome> CompleteAsync(
		AuthProvider provider,
		string code,
		string state,
		CancellationToken cancellationToken = default
	)
	{
		if (!registry.TryGet(provider, out var adapter))
		{
			return ExternalSignInOutcome.Failed(ExternalSignInResult.ProviderUnavailable);
		}

		if (!CredentialToken.TryHash(state, out var stateHash))
		{
			return ExternalSignInOutcome.Failed(ExternalSignInResult.InvalidState);
		}

		var pending = await states.FindByStateHashAsync(stateHash, cancellationToken);
		var now = timeProvider.GetUtcNow();

		// The provider check matters: without it a state issued for one
		// provider could be replayed against another's callback. The purpose
		// likewise: a mailbox grant's state must not sign anyone in.
		if (
			pending is null
			|| pending.Provider != provider
			|| pending.Purpose != OAuthPurpose.SignIn
			|| !pending.TryConsume(now)
		)
		{
			return ExternalSignInOutcome.Failed(ExternalSignInResult.InvalidState);
		}

		// Spend it before the exchange, so a slow or failing provider cannot
		// leave the state open to a second attempt — and of two callbacks at
		// once, only the first gets to exchange.
		if (!await states.ConsumeAsync(pending, cancellationToken))
		{
			return ExternalSignInOutcome.Failed(ExternalSignInResult.InvalidState);
		}

		var identity = await adapter.ExchangeCodeAsync(
			code,
			pending.CodeVerifier,
			RedirectUriFor(provider),
			cancellationToken
		);

		return identity is null
			? ExternalSignInOutcome.Failed(ExternalSignInResult.ProviderRejected)
			: await signInService.SignInAsync(identity.Value, pending.ReturnUrl, cancellationToken);
	}

	/// <summary>
	/// Must match the value registered at the provider byte for byte, which is
	/// why it is built from configuration rather than from the inbound request.
	/// </summary>
	public string RedirectUriFor(AuthProvider provider) =>
		$"{options.Value.RedirectBaseUrl.TrimEnd('/')}/auth/{AuthProviderSlug.For(provider)}/callback";

	/// <summary>
	/// Only a site-relative path is allowed through. An absolute URL here
	/// would turn the callback into an open redirect, handing an attacker a
	/// link that starts on sto.cash and ends wherever they like.
	/// </summary>
	internal static string? SafeReturnUrl(string? returnUrl) =>
		!string.IsNullOrWhiteSpace(returnUrl)
		&& returnUrl.StartsWith('/')
		&& !returnUrl.StartsWith("//", StringComparison.Ordinal)
			? returnUrl
			: null;
}
