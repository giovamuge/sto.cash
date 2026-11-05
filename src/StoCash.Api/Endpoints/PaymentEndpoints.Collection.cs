using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Payments;
using StoCash.Domain.Payments;

namespace StoCash.Api.Endpoints;

/// <summary>Settling by the owner's word, and the emails a payment has caused.</summary>
public static partial class PaymentEndpoints
{
	private static async Task<IResult> MarkPaidAsync(
		Guid id,
		ClaimsPrincipal principal,
		PaymentService paymentService,
		CancellationToken cancellationToken
	)
	{
		var outcome = await paymentService.MarkPaidAsync(
			principal.RequireUserId(),
			id,
			cancellationToken
		);

		return outcome.Result switch
		{
			PaymentReviewResult.Applied => TypedResults.Ok(
				PaymentResponse.FromDomain(outcome.Payment!)
			),
			PaymentReviewResult.NotFound => TypedResults.NotFound(),
			_ => ApiProblem.Conflict("not_payable", "This payment cannot be marked as paid."),
		};
	}

	private static async Task<IResult> NoticesAsync(
		Guid id,
		ClaimsPrincipal principal,
		PaymentService paymentService,
		CancellationToken cancellationToken
	)
	{
		var notices = await paymentService.ListNoticesAsync(
			principal.RequireUserId(),
			id,
			cancellationToken
		);
		return TypedResults.Ok(notices.Select(PaymentNoticeResponse.FromDomain).ToArray());
	}
}
