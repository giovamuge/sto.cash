using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Profiles;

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
		PayeeProfileService service
	)
	{
		var profile = await service.GetAsync(principal.RequireUserId());
		return profile is null
			? TypedResults.NotFound()
			: TypedResults.Ok(
				ProfileResponse.FromDomain(profile, await service.HasAvatarAsync(profile.Id))
			);
	}

	private static async Task<IResult> SaveAsync(
		SaveProfileRequest request,
		ClaimsPrincipal principal,
		PayeeProfileService service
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
			)
		);

		return result.Status switch
		{
			SaveProfileStatus.Saved => TypedResults.Ok(
				ProfileResponse.FromDomain(
					result.Profile!,
					await service.HasAvatarAsync(result.Profile!.Id)
				)
			),
			SaveProfileStatus.SlugTaken => TypedResults.Conflict(new { error = "slug_taken" }),
			SaveProfileStatus.InvalidAccounts => TypedResults.BadRequest(
				new { error = "invalid_accounts" }
			),
			_ => TypedResults.BadRequest(new { error = "invalid" }),
		};
	}

	private static async Task<IResult> SetPasscodeAsync(
		SetPasscodeRequest request,
		ClaimsPrincipal principal,
		PayeeProfileService service
	)
	{
		try
		{
			var set = await service.SetPasscodeAsync(principal.RequireUserId(), request.Passcode);
			return set ? TypedResults.NoContent() : TypedResults.NotFound();
		}
		catch (ArgumentException)
		{
			return TypedResults.BadRequest(new { error = "invalid_passcode" });
		}
	}

	private static async Task<IResult> CheckSlugAsync(
		string slug,
		ClaimsPrincipal principal,
		PayeeProfileService service
	)
	{
		var availability = await service.CheckSlugAsync(principal.RequireUserId(), slug);
		return TypedResults.Ok(
			new SlugAvailabilityResponse(
				slug.Trim().ToLowerInvariant(),
				availability == SlugAvailability.Available,
				availability.ToString()
			)
		);
	}
}
