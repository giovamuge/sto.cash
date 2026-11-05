using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.NotificationSources;
using StoCash.Application.Validation;

namespace StoCash.Api.Endpoints;

public static class ExtractionTemplateEndpoints
{
	public static IEndpointRouteBuilder MapExtractionTemplateEndpoints(
		this IEndpointRouteBuilder app
	)
	{
		var group = app.MapGroup("/notification-sources/{id:guid}/templates")
			.WithTags("Notification Sources")
			.RequireAuthorization()
			.RequireScope(ApiScopes.Mailboxes);

		group.MapPost("/", CreateAsync);
		group.MapGet("/", ListAsync);
		group.MapDelete("/{templateId:guid}", DeleteAsync);

		return app;
	}

	private static async Task<IResult> CreateAsync(
		Guid id,
		CreateExtractionTemplateRequest request,
		ClaimsPrincipal principal,
		ExtractionTemplateService service,
		CancellationToken cancellationToken
	)
	{
		var created = await Validated.RunAsync(() =>
			service.CreateAsync(
				principal.RequireUserId(),
				id,
				request.Name,
				request.BodyText,
				cancellationToken
			)
		);

		if (!created.IsValid)
		{
			return ApiProblem.Invalid(created.Problem);
		}

		return created.Value is { } template
			? TypedResults.Created(
				$"/notification-sources/{id}/templates/{template.Id}",
				ExtractionTemplateResponse.FromDomain(template)
			)
			: TypedResults.NotFound();
	}

	private static async Task<IResult> ListAsync(
		Guid id,
		ClaimsPrincipal principal,
		ExtractionTemplateService service,
		CancellationToken cancellationToken
	)
	{
		var templates = await service.ListAsync(principal.RequireUserId(), id, cancellationToken);
		return TypedResults.Ok(templates.Select(ExtractionTemplateResponse.FromDomain).ToArray());
	}

	private static async Task<IResult> DeleteAsync(
		Guid templateId,
		ClaimsPrincipal principal,
		ExtractionTemplateService service,
		CancellationToken cancellationToken
	)
	{
		var deleted = await service.DeleteAsync(
			principal.RequireUserId(),
			templateId,
			cancellationToken
		);
		return deleted ? TypedResults.NoContent() : TypedResults.NotFound();
	}
}
