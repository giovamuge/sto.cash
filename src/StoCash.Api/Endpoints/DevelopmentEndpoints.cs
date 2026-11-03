using Microsoft.EntityFrameworkCore;
using StoCash.Api.Contracts;
using StoCash.Application.Abstractions;
using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;
using StoCash.Email.Ingestion;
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
				NotificationSourceResolver sourceResolver,
				EmailIngestionPipeline pipeline
			) => await SimulateAsync(request, receiver, sourceResolver, pipeline, timeProvider)
		);

		email.MapPost("/send-test", SendTestAsync);

		app.MapGet("/dev/connected-mailboxes/{id:guid}/verification-code", GetVerificationCodeAsync)
			.WithTags("Dev - Connected mailboxes");

		return app;
	}

	/// <summary>
	/// Simulates a forwarded notification by handing it to the very pipeline
	/// the background poller uses — not a re-implementation of it. Attribution
	/// is a security rule, and a second copy of it here is exactly how the dev
	/// path would come to disagree with the real one.
	/// </summary>
	private static async Task<IResult> SimulateAsync(
		SimulateEmailRequest request,
		IEmailReceiver receiver,
		NotificationSourceResolver sourceResolver,
		EmailIngestionPipeline pipeline,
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

		var scope = await sourceResolver.LoadScopeAsync();
		var result = await pipeline.ProcessAsync(receiver.Receive(rawInput), scope);

		return result.Outcome switch
		{
			MessageIngestionOutcome.VerificationProbe => TypedResults.Ok(
				new { handled = "verification-probe" }
			),
			MessageIngestionOutcome.ForwardingConfirmation => TypedResults.Ok(
				new { handled = "forwarding-confirmation" }
			),
			MessageIngestionOutcome.Unattributable => TypedResults.BadRequest(
				new
				{
					error = "deliveredTo is not a live ingest address, so the message "
						+ "belongs to no account.",
				}
			),
			MessageIngestionOutcome.NotParseable => TypedResults.BadRequest(
				new { error = "Could not extract a payment notification from the message." }
			),
			_ => TypedResults.Ok(ReconciliationResponse.FromResult(result.Reconciliation!.Value)),
		};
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
		var mailbox = await db.ConnectedMailboxes.SingleOrDefaultAsync(candidate =>
			candidate.Id == id
		);

		return mailbox?.VerificationCode is null
			? TypedResults.NotFound()
			: TypedResults.Ok(new { verificationCode = mailbox.VerificationCode });
	}
}
