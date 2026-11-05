using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Profiles;
using StoCash.Application.Validation;

namespace StoCash.Api.Endpoints;

/// <summary>
/// The owner's public profile: one per account, edited as a whole. The public
/// side of the same page is <see cref="PublicProfileEndpoints"/>.
/// </summary>
public static partial class ProfileEndpoints
{
	public static IEndpointRouteBuilder MapProfileEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/profile")
			.WithTags("Profile")
			.RequireAuthorization()
			.RequireScope(ApiScopes.Profile);

		group.MapGet("/", GetAsync);
		group.MapPut("/", SaveAsync);
		group.MapPut("/passcode", SetPasscodeAsync);
		group.MapGet("/slug-availability", CheckSlugAsync);
		group.MapGet("/avatar", GetAvatarAsync);
		group.MapPut("/avatar", SetAvatarAsync);
		group.MapDelete("/avatar", RemoveAvatarAsync);

		return app;
	}

	private static async Task<IResult> GetAsync(
		ClaimsPrincipal principal,
		PayeeProfileService service,
		CancellationToken cancellationToken
	)
	{
		var profile = await service.GetAsync(principal.RequireUserId(), cancellationToken);
		return profile is null
			? TypedResults.NotFound()
			: TypedResults.Ok(
				ProfileResponse.FromDomain(
					profile,
					await service.HasAvatarAsync(profile.Id, cancellationToken)
				)
			);
	}

	private static async Task<IResult> SaveAsync(
		SaveProfileRequest request,
		ClaimsPrincipal principal,
		PayeeProfileService service,
		CancellationToken cancellationToken
	)
	{
		var result = await service.SaveAsync(
			principal.RequireUserId(),
			new ProfileDraft(
				request.Slug,
				request.DisplayName,
				request.Message,
				request.PayoutAccountIds ?? [],
				request.IsPublished
			),
			cancellationToken
		);

		return result.Status switch
		{
			SaveProfileStatus.Saved => TypedResults.Ok(
				ProfileResponse.FromDomain(
					result.Profile!,
					await service.HasAvatarAsync(result.Profile!.Id, cancellationToken)
				)
			),
			SaveProfileStatus.SlugTaken => ApiProblem.Conflict(
				"slug_taken",
				"That link name is already taken."
			),
			SaveProfileStatus.InvalidAccounts => ApiProblem.BadRequest(
				"invalid_accounts",
				"The profile can only show payout accounts the owner has."
			),
			_ => ApiProblem.BadRequest("invalid_profile", "The profile could not be saved."),
		};
	}

	private static async Task<IResult> SetPasscodeAsync(
		SetPasscodeRequest request,
		ClaimsPrincipal principal,
		PayeeProfileService service,
		CancellationToken cancellationToken
	)
	{
		var set = await Validated.RunAsync(() =>
			service.SetPasscodeAsync(principal.RequireUserId(), request.Passcode, cancellationToken)
		);

		if (!set.IsValid)
		{
			return ApiProblem.BadRequest("invalid_passcode", set.Problem);
		}

		return set.Value ? TypedResults.NoContent() : TypedResults.NotFound();
	}

	private static async Task<IResult> CheckSlugAsync(
		string slug,
		ClaimsPrincipal principal,
		PayeeProfileService service,
		CancellationToken cancellationToken
	)
	{
		var availability = await service.CheckSlugAsync(
			principal.RequireUserId(),
			slug,
			cancellationToken
		);
		return TypedResults.Ok(
			new SlugAvailabilityResponse(
				slug.Trim().ToLowerInvariant(),
				availability == SlugAvailability.Available,
				availability.ToString()
			)
		);
	}
}
