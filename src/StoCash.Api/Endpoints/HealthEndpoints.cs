using StoCash.Api.Contracts;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Api.Endpoints;

/// <summary>
/// Whether this instance can serve: the process answers and the database
/// opens. For an uptime monitor and the container healthcheck, so it says
/// nothing else — no version, no counts, nothing worth reading to an attacker.
/// </summary>
public static class HealthEndpoints
{
	public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
	{
		app.MapGet("/health", GetAsync).WithTags("Health").AllowAnonymous();
		return app;
	}

	private static async Task<IResult> GetAsync(
		StoCashDbContext db,
		CancellationToken cancellationToken
	) =>
		await db.Database.CanConnectAsync(cancellationToken)
			? TypedResults.Ok(new HealthResponse("ok"))
			: TypedResults.Json(
				new HealthResponse("database unavailable"),
				statusCode: StatusCodes.Status503ServiceUnavailable
			);
}
