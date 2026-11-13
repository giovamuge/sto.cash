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
	AccountDeletionService accounts,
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

		var pending = await states.RedeemAsync(
			state,
			provider,
			OAuthPurpose.SignIn,
			timeProvider.GetUtcNow(),
			cancellationToken
		);
		if (pending is null)
		{
			return ExternalSignInOutcome.Failed(ExternalSignInResult.InvalidState);
		}

		var identity = await adapter.ExchangeCodeAsync(
			code,
			pending.CodeVerifier,
			RedirectUriFor(provider),
			cancellationToken
		);

		if (identity is null)
		{
			return ExternalSignInOutcome.Failed(ExternalSignInResult.ProviderRejected);
		}

		// An account opened on this address by someone who never proved it
		// goes, whole, before its proven owner signs in: nothing a stranger
		// set up — password, keys, mailboxes — may be waiting inside.
		var unproven = await signInService.FindUnprovenHolderAsync(
			identity.Value,
			cancellationToken
		);
		if (unproven is { } squatted)
		{
			await accounts.DeleteAsync(squatted, cancellationToken);
		}

		return await signInService.SignInAsync(
			identity.Value,
			pending.ReturnUrl,
			cancellationToken
		);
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
