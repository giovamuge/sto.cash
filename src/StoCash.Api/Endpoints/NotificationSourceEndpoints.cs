using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Mailboxes;
using StoCash.Application.NotificationSources;
using StoCash.Application.Validation;

namespace StoCash.Api.Endpoints;

public static partial class NotificationSourceEndpoints
{
	public static IEndpointRouteBuilder MapNotificationSourceEndpoints(
		this IEndpointRouteBuilder app
	)
	{
		var group = app.MapGroup("/notification-sources")
			.WithTags("Notification Sources")
			.RequireAuthorization()
			.RequireScope(ApiScopes.Mailboxes);

		group.MapPost("/", CreateAsync);
		group.MapGet("/", ListAsync);
		group.MapGet("/{id:guid}", GetAsync);
		group.MapGet("/{id:guid}/filter", GetFilterAsync);
		group.MapDelete("/{id:guid}", DeleteAsync);

		return app;
	}

	private static async Task<IResult> CreateAsync(
		CreateNotificationSourceRequest request,
		ClaimsPrincipal principal,
		NotificationSourceService service,
		CancellationToken cancellationToken
	)
	{
		var created = await Validated.RunAsync(() =>
			service.CreateAsync(
				principal.RequireUserId(),
				request.ConnectedMailboxId,
				request.DisplayName,
				request.SenderPattern,
				request.FilterFormat,
				request.ContentKeywords,
				request.AmountLabel,
				request.IbanLabel,
				request.DebtorLabel,
				cancellationToken
			)
		);

		return created.IsValid
			? TypedResults.Created(
				$"/notification-sources/{created.Value!.Id}",
				NotificationSourceResponse.FromDomain(created.Value)
			)
			: ApiProblem.Invalid(created.Problem);
	}

	/// <summary>Every source the caller owns, oldest first.</summary>
	private static async Task<IResult> ListAsync(
		ClaimsPrincipal principal,
		NotificationSourceQueries queries,
		CancellationToken cancellationToken
	)
	{
		var sources = await queries.ListAsync(principal.RequireUserId(), cancellationToken);

		return TypedResults.Ok(sources.Select(NotificationSourceResponse.FromDomain).ToArray());
	}

	private static async Task<IResult> GetAsync(
		Guid id,
		ClaimsPrincipal principal,
		NotificationSourceQueries queries,
		CancellationToken cancellationToken
	)
	{
		var source = await queries.GetAsync(principal.RequireUserId(), id, cancellationToken);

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
