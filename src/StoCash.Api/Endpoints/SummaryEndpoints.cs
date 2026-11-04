using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Summary;

namespace StoCash.Api.Endpoints;

/// <summary>
/// The caller's own counts, for the numbers beside a client's navigation. A
/// signed-in session only: it spans payments, accounts and mailboxes, and a
/// key scoped to one of them has no business reading the others.
/// </summary>
public static class SummaryEndpoints
{
	public static IEndpointRouteBuilder MapSummaryEndpoints(this IEndpointRouteBuilder app)
	{
		app.MapGet("/me/summary", GetAsync)
			.WithTags("Auth")
			.RequireAuthorization(ApiScopes.SessionPolicy);

		return app;
	}

	private static async Task<IResult> GetAsync(
		ClaimsPrincipal principal,
		OwnerSummaryService summaries,
		CancellationToken cancellationToken
	) =>
		TypedResults.Ok(
			OwnerSummaryResponse.FromDomain(
				await summaries.GetAsync(principal.RequireUserId(), cancellationToken)
			)
		);
}
