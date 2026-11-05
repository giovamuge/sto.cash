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
		group
			.MapGet("/{slug}/avatar", GetAvatarAsync)
			.RequireRateLimiting(PublicPaymentEndpoints.RateLimitPolicy);

		return app;
	}

	private static async Task<IResult> GetAsync(
		string slug,
		HttpRequest request,
		PayeeProfileService service,
		CancellationToken cancellationToken
	)
	{
		var lookup = await service.FindPublicAsync(
			slug,
			request.Headers[AccessHeader],
			cancellationToken
		);

		return lookup.Status switch
		{
			PublicProfileStatus.Open => TypedResults.Ok(
				PublicProfileResponse.FromDomain(
					lookup.Profile!,
					lookup.Accounts!,
					await service.HasAvatarAsync(lookup.Profile!.Id, cancellationToken)
				)
			),
			PublicProfileStatus.NeedsPasscode => TypedResults.Json(
				new PasscodeRequiredResponse(true),
				statusCode: StatusCodes.Status401Unauthorized
			),
			_ => TypedResults.NotFound(),
		};
	}

	/// <summary>
	/// The picture, under the same rule as the page: published, and opened with
	/// the code when there is one. Anything else answers as if there were none.
	/// </summary>
	private static async Task<IResult> GetAvatarAsync(
		string slug,
		HttpRequest request,
		PayeeProfileService service,
		CancellationToken cancellationToken
	)
	{
		var avatar = await service.GetPublicAvatarAsync(
			slug,
			request.Headers[AccessHeader],
			cancellationToken
		);
		return avatar is null
			? TypedResults.NotFound()
			: TypedResults.File(avatar.Content, avatar.ContentType, lastModified: avatar.UpdatedAt);
	}

	private static async Task<IResult> UnlockAsync(
		string slug,
		UnlockProfileRequest request,
		PayeeProfileService service,
		CancellationToken cancellationToken
	)
	{
		var result = await service.UnlockAsync(
			slug,
			request.Passcode ?? string.Empty,
			cancellationToken
		);

		if (result.NotFound)
		{
			return TypedResults.NotFound();
		}

		return result.Check switch
		{
			PasscodeCheck.Accepted => TypedResults.Ok(
				new UnlockProfileResponse(result.AccessToken!, result.ExpiresAt!.Value)
			),
			PasscodeCheck.LockedOut => ApiProblem.Create(
				StatusCodes.Status423Locked,
				"locked",
				"Too many wrong codes; try again later."
			),
			_ => ApiProblem.Forbidden("wrong_passcode", "That code is not right."),
		};
	}
}
