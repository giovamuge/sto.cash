using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Mailboxes;
using StoCash.Application.NotificationSources;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Api.Endpoints;

public static partial class NotificationSourceEndpoints
{
	public static IEndpointRouteBuilder MapNotificationSourceEndpoints(
		this IEndpointRouteBuilder app
	)
	{
		var group = app.MapGroup("/notification-sources")
			.WithTags("Notification Sources")
			.RequireAuthorization();

		group.MapPost("/", CreateAsync);
		group.MapGet("/", ListAsync);
		group.MapGet("/{id:guid}", GetAsync);
		group.MapGet("/{id:guid}/filter", GetFilterAsync);
		group.MapPost("/{id:guid}/send-probe", SendProbeAsync);
		group.MapDelete("/{id:guid}", DeleteAsync);

		return app;
	}

	private static async Task<IResult> CreateAsync(
		CreateNotificationSourceRequest request,
		ClaimsPrincipal principal,
		NotificationSourceService service
	)
	{
		try
		{
			var source = await service.CreateAsync(
				principal.RequireUserId(),
				request.ConnectedMailboxId,
				request.DisplayName,
				request.SenderPattern,
				request.FilterFormat,
				request.ContentKeywords,
				request.AmountLabel,
				request.IbanLabel,
				request.DebtorLabel,
				request.PayoutAccountId
			);

			return TypedResults.Created(
				$"/notification-sources/{source.Id}",
				NotificationSourceResponse.FromDomain(source)
			);
		}
		catch (ArgumentException ex)
		{
			return TypedResults.BadRequest(new { error = ex.Message });
		}
	}

	/// <summary>
	/// Every source the caller owns. Ordered client-side: SQLite/EF Core
	/// cannot translate ORDER BY on a DateTimeOffset column, the same
	/// limitation worked around in PaymentCandidateResolver.
	/// </summary>
	private static async Task<IResult> ListAsync(ClaimsPrincipal principal, StoCashDbContext db)
	{
		var ownerUserId = principal.RequireUserId();

		var sources = await db
			.NotificationSources.Where(source => source.OwnerUserId == ownerUserId)
			.ToListAsync();

		sources.Sort(static (left, right) => left.CreatedAt.CompareTo(right.CreatedAt));

		return TypedResults.Ok(sources.Select(NotificationSourceResponse.FromDomain));
	}

	private static async Task<IResult> GetAsync(
		Guid id,
		ClaimsPrincipal principal,
		StoCashDbContext db
	)
	{
		var ownerUserId = principal.RequireUserId();

		var source = await db.NotificationSources.SingleOrDefaultAsync(candidate =>
			candidate.Id == id && candidate.OwnerUserId == ownerUserId
		);

		return source is null
			? TypedResults.NotFound()
			: TypedResults.Ok(NotificationSourceResponse.FromDomain(source));
	}

	/// <summary>
	/// Takes a bank off its mailbox. The owner's own filter keeps forwarding
	/// its mail, which then matches no source — the client tells them to
	/// delete it.
	/// </summary>
	private static async Task<IResult> DeleteAsync(
		Guid id,
		ClaimsPrincipal principal,
		MailboxRemovalService removals,
		CancellationToken cancellationToken
	) =>
		await removals.RemoveSourceAsync(principal.RequireUserId(), id, cancellationToken)
			? TypedResults.NoContent()
			: TypedResults.NotFound();
}
