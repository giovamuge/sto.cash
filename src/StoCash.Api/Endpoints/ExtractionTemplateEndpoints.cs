using StoCash.Api.Contracts;
using StoCash.Application.NotificationSources;

namespace StoCash.Api.Endpoints;

public static class ExtractionTemplateEndpoints
{
	public static IEndpointRouteBuilder MapExtractionTemplateEndpoints(
		this IEndpointRouteBuilder app
	)
	{
		var group = app.MapGroup("/notification-sources/{id:guid}/templates")
			.WithTags("Notification Sources");

		group.MapPost("/", CreateAsync);
		group.MapGet("/", ListAsync);
		group.MapDelete("/{templateId:guid}", DeleteAsync);

		return app;
	}

	private static async Task<IResult> CreateAsync(
		Guid id,
		CreateExtractionTemplateRequest request,
		ExtractionTemplateService service
	)
	{
		try
		{
			var template = await service.CreateAsync(id, request.Name, request.BodyText);

			return template is null
				? TypedResults.NotFound()
				: TypedResults.Created(
					$"/notification-sources/{id}/templates/{template.Id}",
					ExtractionTemplateResponse.FromDomain(template)
				);
		}
		catch (ArgumentException ex)
		{
			return TypedResults.BadRequest(new { error = ex.Message });
		}
	}

	private static async Task<IResult> ListAsync(Guid id, ExtractionTemplateService service)
	{
		var templates = await service.ListAsync(id);
		return TypedResults.Ok(templates.Select(ExtractionTemplateResponse.FromDomain));
	}

	private static async Task<IResult> DeleteAsync(
		Guid templateId,
		ExtractionTemplateService service
	)
	{
		var deleted = await service.DeleteAsync(templateId);
		return deleted ? TypedResults.NoContent() : TypedResults.NotFound();
	}
}
