using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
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
		var group = app.MapGroup("/notification-sources").WithTags("Notification Sources");

		group.MapPost("/", CreateAsync);
		group.MapGet("/{id:guid}", GetAsync);
		group.MapGet("/{id:guid}/filter", GetFilterAsync);
		group.MapPost("/{id:guid}/resend-verification", ResendVerificationAsync);

		return app;
	}

	private static async Task<IResult> CreateAsync(
		CreateNotificationSourceRequest request,
		NotificationSourceService service
	)
	{
		try
		{
			var source = await service.CreateAsync(
				request.DisplayName,
				request.SenderPattern,
				request.FilterFormat,
				request.MailboxAddress,
				request.ContentKeywords,
				request.AmountLabel,
				request.IbanLabel,
				request.DebtorLabel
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

	private static async Task<IResult> GetAsync(Guid id, StoCashDbContext db)
	{
		var source = await db.NotificationSources.SingleOrDefaultAsync(candidate =>
			candidate.Id == id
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
		StoCashDbContext db,
		MailFilterGeneratorRegistry generators,
		IOptions<ImapReceiverOptions> imapOptions
	)
	{
		var source = await db.NotificationSources.SingleOrDefaultAsync(candidate =>
			candidate.Id == id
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
		NotificationSourceService service
	)
	{
		var source = await service.ResendVerificationAsync(id);

		return source is null
			? TypedResults.NotFound()
			: TypedResults.Ok(NotificationSourceResponse.FromDomain(source));
	}
}
