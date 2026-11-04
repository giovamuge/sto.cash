using StoCash.Api.Contracts;
using StoCash.Application.Abstractions;
using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;
using StoCash.Application.Reconciliation;
using StoCash.Application.Webhooks;
using StoCash.Email.Ingestion;

namespace StoCash.Api.Endpoints;

/// <summary>Simulating a forwarded notification, end to end.</summary>
public static partial class DevelopmentEndpoints
{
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
		PaymentCallbackDelivery callbacks,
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

		// As the relay does, so the callback a simulation settles is observable.
		if (result.Reconciliation is { Outcome: ReconciliationOutcome.Matched, PaymentId: { } id })
		{
			await callbacks.DeliverAsync(id);
		}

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
}
