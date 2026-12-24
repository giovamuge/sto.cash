using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Payments;
using StoCash.Application.Webhooks;
using StoCash.Domain.Payments;

namespace StoCash.Api.Endpoints;

/// <summary>
/// POST /payments/{id}/simulate: a test payment's outcome, chosen by the
/// integrator, and its event delivered at once rather than at the next worker
/// run — the point is to watch an integration react.
/// </summary>
public static partial class PaymentEndpoints
{
	private static async Task<IResult> SimulateAsync(
		Guid id,
		SimulatePaymentRequest request,
		ClaimsPrincipal principal,
		PaymentService payments,
		PaymentCallbackDelivery callbacks,
		CancellationToken cancellationToken
	)
	{
		if (request.ToEventType() is not { } outcome)
		{
			return ApiProblem.Invalid(
				"outcome must be payment.paid, payment.needs_review or payment.expired."
			);
		}

		var userId = principal.RequireUserId();
		var simulated = await payments.SimulateAsync(userId, id, outcome, cancellationToken);

		if (simulated.Result == PaymentReviewResult.NotFound)
		{
			return TypedResults.NotFound();
		}

		if (simulated.Result == PaymentReviewResult.NotAwaitingReview)
		{
			return ApiProblem.Conflict(
				"not_simulable",
				$"This test payment is {simulated.Payment!.Status} and cannot become {request.Outcome}."
			);
		}

		await callbacks.DeliverAsync(id, cancellationToken);
		var payment = await payments.GetAsync(userId, id, test: true, cancellationToken);
		return TypedResults.Ok(PaymentResponse.FromDomain(payment!));
	}
}
