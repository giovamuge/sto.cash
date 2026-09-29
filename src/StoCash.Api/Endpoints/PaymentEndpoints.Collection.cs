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
		PaymentService paymentService
	)
	{
		var outcome = await paymentService.MarkPaidAsync(principal.RequireUserId(), id);

		return outcome.Result switch
		{
			PaymentReviewResult.Applied => TypedResults.Ok(
				PaymentResponse.FromDomain(outcome.Payment!)
			),
			PaymentReviewResult.NotFound => TypedResults.NotFound(),
			_ => TypedResults.Conflict(new { error = "not_payable" }),
		};
	}

	private static async Task<IResult> NoticesAsync(
		Guid id,
		ClaimsPrincipal principal,
		PaymentService paymentService
	)
	{
		var notices = await paymentService.ListNoticesAsync(principal.RequireUserId(), id);
		return TypedResults.Ok(notices.Select(PaymentNoticeResponse.FromDomain));
	}
}
