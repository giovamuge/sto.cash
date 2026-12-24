using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Plans;

namespace StoCash.Api.Endpoints;

/// <summary>
/// The caller's plan and how much of it is used. A signed-in session only,
/// like the summary: it spans payments and mailboxes.
/// </summary>
public static class PlanEndpoints
{
	public static IEndpointRouteBuilder MapPlanEndpoints(this IEndpointRouteBuilder app)
	{
		app.MapGet("/me/plan", GetAsync)
			.WithTags("Auth")
			.RequireAuthorization(ApiScopes.SessionPolicy);

		return app;
	}

	private static async Task<IResult> GetAsync(
		ClaimsPrincipal principal,
		PlanService plans,
		CancellationToken cancellationToken
	) =>
		TypedResults.Ok(
			PlanResponse.FromApplication(
				await plans.GetAsync(principal.RequireUserId(), cancellationToken)
			)
		);
}
