using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Schedules;
using StoCash.Application.Validation;

namespace StoCash.Api.Endpoints;

/// <summary>
/// Recurring requests. Each instalment is an ordinary payment, listed under
/// /schedules/{id}/payments and handled everywhere else like any other.
/// </summary>
public static class ScheduleEndpoints
{
	public static IEndpointRouteBuilder MapScheduleEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/schedules")
			.WithTags("Schedules")
			.RequireAuthorization()
			.RequireScope(ApiScopes.Payments);

		group.MapPost("/", CreateAsync).RequireVerifiedEmail();
		group.MapGet("/", ListAsync);
		group.MapGet("/{id:guid}", GetAsync);
		group.MapGet("/{id:guid}/payments", PaymentsAsync);
		group.MapPost("/{id:guid}/pause", PauseAsync);
		group.MapPost("/{id:guid}/resume", ResumeAsync);
		group.MapPost("/{id:guid}/end", EndAsync);

		return app;
	}

	private static async Task<IResult> CreateAsync(
		CreateScheduleRequest request,
		ClaimsPrincipal principal,
		ScheduleService service,
		CancellationToken cancellationToken
	)
	{
		var created = await Validated.RunAsync(() =>
			service.CreateAsync(
				principal.RequireUserId(),
				request.ToTerms(),
				request.Frequency,
				request.Interval,
				request.FirstDueDate,
				request.Occurrences,
				cancellationToken
			)
		);

		return created.IsValid
			? TypedResults.Created(
				$"/schedules/{created.Value!.Id}",
				ScheduleResponse.FromDomain(created.Value)
			)
			: ApiProblem.Invalid(created.Problem);
	}

	private static async Task<IResult> ListAsync(
		int? offset,
		int? limit,
		string? cursor,
		ClaimsPrincipal principal,
		ScheduleService service,
		HttpResponse response,
		CancellationToken cancellationToken
	)
	{
		if (!Paging.TryRead(limit, offset, cursor, out var page))
		{
			return Paging.InvalidCursor();
		}

		var schedules = await service.ListAsync(principal.RequireUserId(), page, cancellationToken);
		return Paging.Respond(schedules, response, ScheduleResponse.FromDomain);
	}

	private static async Task<IResult> GetAsync(
		Guid id,
		ClaimsPrincipal principal,
		ScheduleService service,
		CancellationToken cancellationToken
	)
	{
		var schedule = await service.GetAsync(principal.RequireUserId(), id, cancellationToken);
		return schedule is null
			? TypedResults.NotFound()
			: TypedResults.Ok(ScheduleResponse.FromDomain(schedule));
	}

	private static async Task<IResult> PaymentsAsync(
		Guid id,
		int? limit,
		string? cursor,
		ClaimsPrincipal principal,
		ScheduleService service,
		HttpResponse response,
		CancellationToken cancellationToken
	)
	{
		if (!Paging.TryRead(limit, null, cursor, out var page))
		{
			return Paging.InvalidCursor();
		}

		var payments = await service.ListOccurrencesAsync(
			principal.RequireUserId(),
			id,
			page,
			cancellationToken
		);
		return Paging.Respond(payments, response, PaymentResponse.FromDomain);
	}

	private static async Task<IResult> PauseAsync(
		Guid id,
		ClaimsPrincipal principal,
		ScheduleService service,
		CancellationToken cancellationToken
	) => Changed(await service.PauseAsync(principal.RequireUserId(), id, cancellationToken));

	private static async Task<IResult> ResumeAsync(
		Guid id,
		ClaimsPrincipal principal,
		ScheduleService service,
		CancellationToken cancellationToken
	) => Changed(await service.ResumeAsync(principal.RequireUserId(), id, cancellationToken));

	private static async Task<IResult> EndAsync(
		Guid id,
		ClaimsPrincipal principal,
		ScheduleService service,
		CancellationToken cancellationToken
	) => Changed(await service.EndAsync(principal.RequireUserId(), id, cancellationToken));

	/// <summary>
	/// False covers both "not yours" and "already in that state"; neither is
	/// worth telling apart to a caller who can simply re-read the schedule.
	/// </summary>
	private static IResult Changed(bool changed) =>
		changed
			? TypedResults.NoContent()
			: ApiProblem.Conflict(
				"unchanged",
				"The schedule is not yours, or is already in that state."
			);
}
