using System.Security.Claims;
using Microsoft.Extensions.Options;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Configuration;
using StoCash.Application.Mailboxes;

namespace StoCash.Api.Endpoints;

/// <summary>
/// Whether mail is still coming in.
///
/// The console shows this beside every page title, and it is the one number
/// that tells an owner their reconciliation is alive: payments simply stay
/// Pending when ingestion has stopped, which looks identical to nobody having
/// paid yet. The value is the caller's own (see IngestionStatusService): in
/// Cloud the ingestion mailbox is shared, and what it did for other tenants is
/// not theirs to see.
/// </summary>
public static class IngestionStatusEndpoints
{
	public static IEndpointRouteBuilder MapIngestionStatusEndpoints(this IEndpointRouteBuilder app)
	{
		app.MapGet("/ingestion/status", GetAsync)
			.WithTags("Ingestion")
			.RequireAuthorization()
			.RequireScope(ApiScopes.Mailboxes);

		return app;
	}

	private static async Task<IResult> GetAsync(
		ClaimsPrincipal principal,
		IngestionStatusService status,
		IOptions<DeploymentOptions> deployment,
		CancellationToken cancellationToken
	)
	{
		var lastIngestedAt = await status.LastIngestedAtAsync(
			principal.RequireUserId(),
			cancellationToken
		);

		return TypedResults.Ok(new IngestionStatusResponse(lastIngestedAt, deployment.Value.Mode));
	}
}
