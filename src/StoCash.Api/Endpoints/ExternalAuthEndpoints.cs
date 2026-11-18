using StoCash.Api.Contracts;
using StoCash.Application.Identity;
using StoCash.Domain.Identity;

namespace StoCash.Api.Endpoints;

/// <summary>
/// Sign-in through an external provider: hand the user off, then take them
/// back.
///
/// Both routes are anonymous by necessity — the point of the flow is that the
/// caller has no credential yet — and both refuse anything they cannot fully
/// account for. A callback whose state is unknown, spent, expired, or issued
/// for a different provider is rejected without distinguishing which, because
/// all four are the shape of a forged or replayed callback.
/// </summary>
public static partial class ExternalAuthEndpoints
{
	/// <summary>
	/// Starting writes a row (the single-use state) and finishing redeems one,
	/// both anonymously: without a limit, a flood of either holds SQLite's one
	/// writer, which the worker needs too. Shared with the Gmail callback.
	/// </summary>
	public const string RateLimitPolicy = "oauth";

	public static IEndpointRouteBuilder MapExternalAuthEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/auth").WithTags("Auth");

		group.MapGet("/providers", ListProviders);
		group.MapGet("/{provider}/start", StartAsync).RequireRateLimiting(RateLimitPolicy);
		group.MapGet("/{provider}/callback", CallbackAsync).RequireRateLimiting(RateLimitPolicy);
		group.MapPost("/app/exchange", ExchangeAsync).RequireRateLimiting(RateLimitPolicy);

		return app;
	}

	/// <summary>
	/// What this deployment actually offers, so a client can render only the
	/// buttons that will work.
	/// </summary>
	private static IResult ListProviders(ExternalAuthProviderRegistry registry) =>
		TypedResults.Ok(registry.Available.Select(AuthProviderSlug.For).ToArray());

	private static async Task<IResult> StartAsync(
		string provider,
		string? returnUrl,
		string? appChallenge,
		OAuthFlowService flow,
		CancellationToken cancellationToken
	)
	{
		if (!AuthProviderSlug.TryParse(provider, out var parsed))
		{
			return TypedResults.NotFound();
		}

		if (appChallenge is not null && !AppSignInHandoff.IsWellFormed(appChallenge))
		{
			return ApiProblem.BadRequest(
				"invalid_app_challenge",
				"appChallenge must be an S256 challenge: 43 base64url characters."
			);
		}

		var outcome = await flow.StartAsync(
			parsed.Value,
			returnUrl,
			appChallenge,
			cancellationToken
		);

		return outcome.AuthorizationUrl is { } url
			? TypedResults.Redirect(url)
			: TypedResults.NotFound();
	}

	private static async Task<IResult> CallbackAsync(
		string provider,
		string? code,
		string? state,
		string? error,
		OAuthFlowService flow,
		CancellationToken cancellationToken
	)
	{
		if (!AuthProviderSlug.TryParse(provider, out var parsed))
		{
			return TypedResults.NotFound();
		}

		// The user declined consent, or the provider refused. Not an error on
		// our side, and not worth a 500.
		if (error is { Length: > 0 })
		{
			return ApiProblem.BadRequest("authorization_denied", "Authorization was not granted.");
		}

		if (code is not { Length: > 0 } || state is not { Length: > 0 })
		{
			return ApiProblem.BadRequest(
				"authorization_incomplete",
				"Missing authorization code or state."
			);
		}

		var outcome = await flow.CompleteAsync(parsed.Value, code, state, cancellationToken);

		if (outcome is { Result: ExternalSignInResult.Success, HandoffCode: { } handoff })
		{
			return TypedResults.Ok(new AppHandoffResponse(handoff));
		}

		return outcome.Result switch
		{
			ExternalSignInResult.Success => TypedResults.Ok(
				new SignInResponse(outcome.SessionToken!, UserResponse.FromDomain(outcome.User!))
			),
			ExternalSignInResult.ProviderUnavailable => TypedResults.NotFound(),
			ExternalSignInResult.UnverifiedEmailCollision => ApiProblem.Conflict(
				"unverified_email_collision",
				"That email address already belongs to a StoCash account, and "
					+ "the provider does not report it as verified. Sign in with your "
					+ "password and link the provider from your account instead."
			),
			_ => ApiProblem.BadRequest("sign_in_failed", "Sign-in could not be completed."),
		};
	}
}
