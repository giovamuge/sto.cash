using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Configuration;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Api.Endpoints;

/// <summary>
/// Whether mail is still coming in.
///
/// The console shows this beside every page title, and it is the one number
/// that tells an owner their reconciliation is alive: payments simply stay
/// Pending when ingestion has stopped, which looks identical to nobody having
/// paid yet. The checkpoint is the honest source — it advances only when a
/// message was actually processed — so a stale value means stalled ingestion
/// rather than a stale display.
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

	/// <summary>
	/// Maxed client-side: SQLite/EF Core cannot translate an aggregate over a
	/// DateTimeOffset column, the same limitation worked around wherever this
	/// codebase orders by one. There is one row per folder, so the read is
	/// bounded by the mailbox count rather than by traffic.
	/// </summary>
	private static async Task<IResult> GetAsync(
		StoCashDbContext db,
		IOptions<DeploymentOptions> deployment
	)
	{
		var checkpoints = await db.MailboxCheckpoints.ToListAsync();

		DateTimeOffset? lastIngestedAt =
			checkpoints.Count == 0 ? null : checkpoints.Max(checkpoint => checkpoint.UpdatedAt);

		return TypedResults.Ok(new IngestionStatusResponse(lastIngestedAt, deployment.Value.Mode));
	}
}
