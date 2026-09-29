using StoCash.Api.Contracts;
using StoCash.Application.Profiles;
using StoCash.Domain.Profiles;

namespace StoCash.Api.Endpoints;

/// <summary>
/// sto.cash/{slug} as an anonymous visitor reaches it. Reading shares the
/// payer-view rate limit; typing a code has a far stricter one of its own on
/// top of the per-profile lockout, since it is the one guessable thing here.
/// </summary>
public static class PublicProfileEndpoints
{
	public const string UnlockRateLimitPolicy = "profile-unlock";

	/// <summary>Carries the token a correct code earned. A header, never the URL.</summary>
	public const string AccessHeader = "X-Profile-Access";

	public static IEndpointRouteBuilder MapPublicProfileEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/u").WithTags("Public").AllowAnonymous();

		group
			.MapGet("/{slug}", GetAsync)
			.RequireRateLimiting(PublicPaymentEndpoints.RateLimitPolicy);
		group.MapPost("/{slug}/unlock", UnlockAsync).RequireRateLimiting(UnlockRateLimitPolicy);

		return app;
	}

	private static async Task<IResult> GetAsync(
		string slug,
		HttpRequest request,
		PayeeProfileService service
	)
	{
		var lookup = await service.FindPublicAsync(slug, request.Headers[AccessHeader]);

		return lookup.Status switch
		{
			PublicProfileStatus.Open => TypedResults.Ok(
				PublicProfileResponse.FromDomain(lookup.Profile!, lookup.Accounts!)
			),
			PublicProfileStatus.NeedsPasscode => TypedResults.Json(
				new { requiresPasscode = true },
				statusCode: StatusCodes.Status401Unauthorized
			),
			_ => TypedResults.NotFound(),
		};
	}

	private static async Task<IResult> UnlockAsync(
		string slug,
		UnlockProfileRequest request,
		PayeeProfileService service
	)
	{
		var result = await service.UnlockAsync(slug, request.Passcode ?? string.Empty);

		if (result.NotFound)
		{
			return TypedResults.NotFound();
		}

		return result.Check switch
		{
			PasscodeCheck.Accepted => TypedResults.Ok(
				new UnlockProfileResponse(result.AccessToken!, result.ExpiresAt!.Value)
			),
			PasscodeCheck.LockedOut => TypedResults.Json(
				new { error = "locked" },
				statusCode: StatusCodes.Status423Locked
			),
			_ => TypedResults.Json(
				new { error = "wrong_passcode" },
				statusCode: StatusCodes.Status403Forbidden
			),
		};
	}
}
