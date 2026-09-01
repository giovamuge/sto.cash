using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Abstractions;
using StoCash.Application.NotificationSources;
using StoCash.Email.Configuration;
using StoCash.Email.Filters;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Api.Endpoints;

public static class NotificationSourceEndpoints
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
		group.MapPost("/{id:guid}/resend-verification", ResendVerificationAsync);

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
				request.DisplayName,
				request.SenderPattern,
				request.FilterFormat,
				request.MailboxAddress,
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
	/// Serves the mailbox-side rule for this source. The generator is resolved
	/// from the source's configured format, so this endpoint never switches on
	/// <see cref="Domain.Notifications.FilterFormat"/> itself.
	/// </summary>
	private static async Task<IResult> GetFilterAsync(
		Guid id,
		ClaimsPrincipal principal,
		StoCashDbContext db,
		MailFilterGeneratorRegistry generators,
		IOptions<ImapReceiverOptions> imapOptions
	)
	{
		var ownerUserId = principal.RequireUserId();

		var source = await db.NotificationSources.SingleOrDefaultAsync(candidate =>
			candidate.Id == id && candidate.OwnerUserId == ownerUserId
		);

		if (source is null)
		{
			return TypedResults.NotFound();
		}

		var generator = generators.For(source.FilterFormat);
		var request = new MailFilterRequest(
			source.Id,
			source.SenderPattern,
			source.ContentKeywords,
			imapOptions.Value.Username,
			source.MailboxAddress,
			source.CreatedAt
		);

		return TypedResults.Text(generator.Generate(request), generator.ContentType);
	}

	private static async Task<IResult> ResendVerificationAsync(
		Guid id,
		ClaimsPrincipal principal,
		NotificationSourceService service
	)
	{
		var source = await service.ResendVerificationAsync(principal.RequireUserId(), id);

		return source is null
			? TypedResults.NotFound()
			: TypedResults.Ok(NotificationSourceResponse.FromDomain(source));
	}
}
