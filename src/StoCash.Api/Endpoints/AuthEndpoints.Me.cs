using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Identity;

namespace StoCash.Api.Endpoints;

/// <summary>The signed-in user's own account.</summary>
public static partial class AuthEndpoints
{
	private static async Task<IResult> MeAsync(
		ClaimsPrincipal principal,
		UserProfileService profiles,
		CancellationToken cancellationToken
	)
	{
		var user = await profiles.FindAsync(principal.RequireUserId(), cancellationToken);

		return user is null
			? TypedResults.NotFound()
			: TypedResults.Ok(UserResponse.FromDomain(user));
	}

	/// <summary>
	/// Only ever acts on the caller's own id, taken from the authenticated
	/// principal — there is no id in the route or body to tamper with, so one
	/// user cannot edit another's profile.
	/// </summary>
	private static async Task<IResult> UpdateProfileAsync(
		UpdateProfileRequest request,
		ClaimsPrincipal principal,
		UserProfileService profiles,
		CancellationToken cancellationToken
	)
	{
		var result = await profiles.UpdateAsync(
			principal.RequireUserId(),
			request.DisplayName,
			request.DefaultCallbackUrl,
			cancellationToken
		);

		return result.Status switch
		{
			UpdateProfileStatus.Updated => TypedResults.Ok(UserResponse.FromDomain(result.User!)),
			UpdateProfileStatus.InvalidCallbackUrl => TypedResults.ValidationProblem(
				new Dictionary<string, string[]>
				{
					[nameof(request.DefaultCallbackUrl)] = [result.Problem!],
				},
				extensions: new Dictionary<string, object?>
				{
					[ApiProblem.CodeMember] = ApiProblem.InvalidRequest,
				}
			),
			_ => TypedResults.NotFound(),
		};
	}
}
