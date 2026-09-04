using Microsoft.EntityFrameworkCore;
using StoCash.Api.Contracts;
using StoCash.Application.Abstractions;
using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;
using StoCash.Application.Reconciliation;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Api.Endpoints;

/// <summary>
/// Endpoints that exist only to exercise the system without real mail
/// infrastructure. They are mapped exclusively in the Development environment
/// and must never be enabled in production configuration.
/// </summary>
public static class DevelopmentEndpoints
{
	public static IEndpointRouteBuilder MapDevelopmentEndpoints(
		this IEndpointRouteBuilder app,
		TimeProvider timeProvider
	)
	{
		var email = app.MapGroup("/dev/email").WithTags("Dev - Email simulation");

		email.MapPost(
			"/simulate",
			async (
				SimulateEmailRequest request,
				IEmailReceiver receiver,
				IEmailParser parser,
				ReconciliationService reconciliation,
				NotificationSourceVerificationService verification,
				NotificationSourceResolver sourceResolver
			) =>
				await SimulateAsync(
					request,
					receiver,
					parser,
					reconciliation,
					verification,
					sourceResolver,
					timeProvider
				)
		);

		email.MapPost("/send-test", SendTestAsync);

		app.MapGet(
				"/dev/notification-sources/{id:guid}/verification-code",
				GetVerificationCodeAsync
			)
			.WithTags("Dev - Notification sources");

		return app;
	}

	/// <summary>
	/// Simulates a forwarded notification through the same steps the
	/// background poller uses, so what is exercised here is the real path.
	/// </summary>
	private static async Task<IResult> SimulateAsync(
		SimulateEmailRequest request,
		IEmailReceiver receiver,
		IEmailParser parser,
		ReconciliationService reconciliation,
		NotificationSourceVerificationService verification,
		NotificationSourceResolver sourceResolver,
		TimeProvider timeProvider
	)
	{
		var receivedAt = request.ReceivedAt ?? timeProvider.GetUtcNow();
		var rawInput = new RawEmailInput(
			request.From,
			request.Subject,
			request.Body,
			receivedAt,
			request.DeliveredTo
		);

		var message = receiver.Receive(rawInput);

		if (await verification.TryHandleAsync(message))
		{
			return TypedResults.Ok(new { handled = "verification-probe" });
		}

		var match = await sourceResolver.ResolveAsync(message.From);
		var notification = parser.Parse(message, match.Source, match.Templates);

		if (notification is null)
		{
			return TypedResults.BadRequest(
				new { error = "Could not extract a payment notification from the message." }
			);
		}

		// Same attribution rule as the real ingestion path: the matched source
		// says whose notification this is, and without one the tokenless
		// fallbacks refuse to run.
		var result = await reconciliation.ReconcileAsync(notification, match.Source?.OwnerUserId);
		return TypedResults.Ok(ReconciliationResponse.FromResult(result));
	}

	private static async Task<IResult> SendTestAsync(
		SendTestEmailRequest request,
		IEmailSender sender
	)
	{
		await sender.SendAsync(new OutgoingEmailMessage(request.To, request.Subject, request.Body));

		return TypedResults.Ok();
	}

	private static async Task<IResult> GetVerificationCodeAsync(Guid id, StoCashDbContext db)
	{
		var source = await db.NotificationSources.SingleOrDefaultAsync(candidate =>
			candidate.Id == id
		);

		return source is null
			? TypedResults.NotFound()
			: TypedResults.Ok(new { verificationCode = source.VerificationCode });
	}
}
