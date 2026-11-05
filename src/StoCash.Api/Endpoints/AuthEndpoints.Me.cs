using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Validation;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Api.Endpoints;

/// <summary>The signed-in user's own account.</summary>
public static partial class AuthEndpoints
{
	private static async Task<IResult> MeAsync(
		ClaimsPrincipal principal,
		UserStore users,
		CancellationToken cancellationToken
	)
	{
		var user = await users.FindByIdAsync(principal.RequireUserId(), cancellationToken);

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
		UserStore users,
		CancellationToken cancellationToken
	)
	{
		var user = await users.FindByIdAsync(principal.RequireUserId(), cancellationToken);

		if (user is null)
		{
			return TypedResults.NotFound();
		}

		user.Rename(request.DisplayName);

		// A malformed URL is the user's typo, not a fault: report it as a bad
		// request rather than letting it surface as a 500.
		if (
			Validated.Check(() => user.SetDefaultCallbackUrl(request.DefaultCallbackUrl)) is
			{ } problem
		)
		{
			return TypedResults.ValidationProblem(
				new Dictionary<string, string[]>
				{
					[nameof(request.DefaultCallbackUrl)] = [problem],
				},
				extensions: new Dictionary<string, object?>
				{
					[ApiProblem.CodeMember] = ApiProblem.InvalidRequest,
				}
			);
		}

		await users.UpdateAsync(user, cancellationToken);
		return TypedResults.Ok(UserResponse.FromDomain(user));
	}
}
