using StoCash.Api.Contracts;
using StoCash.Application.Payments;
using StoCash.Application.Payouts;

namespace StoCash.Api.Endpoints;

/// <summary>
/// The routes a payer reaches without an account: read what they owe, and
/// report what they did about it.
///
/// These are the only endpoints an unauthenticated caller can reach, which
/// shapes both of them. The response is a hand-built minimal projection rather
/// than the owner's view of the payment. And the write cannot touch payment
/// state at all — an "opened" event must never be able to look like a
/// reconciliation, so it lands in a separate table with its own vocabulary.
///
/// Both are rate limited. A token is 40 bits, far too many to enumerate over
/// HTTP at a sane request rate, but only if the rate is actually capped.
/// </summary>
public static class PublicPaymentEndpoints
{
	/// <summary>Named so EdgeServiceCollectionExtensions can configure the limiter for it.</summary>
	public const string RateLimitPolicy = "public-payment";

	public static IEndpointRouteBuilder MapPublicPaymentEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/pay")
			.WithTags("Public")
			.RequireRateLimiting(RateLimitPolicy)
			.AllowAnonymous();

		group.MapGet("/{token}", GetAsync);
		group.MapPost("/{token}/events", RecordEventAsync);

		return app;
	}

	private static async Task<IResult> GetAsync(
		string token,
		PublicPaymentService publicPayments,
		PayoutAccountService payouts,
		CancellationToken cancellationToken
	)
	{
		var payment = await publicPayments.FindByTokenAsync(token, cancellationToken);
		if (payment is null)
		{
			return TypedResults.NotFound();
		}

		// Null when the owner has configured no payout account yet: the page
		// still shows the amount and the reference, just no way to pay from it.
		var payee = await payouts.ResolveForPaymentAsync(
			payment.OwnerUserId,
			payment.PayoutAccountId,
			cancellationToken
		);

		return TypedResults.Ok(PublicPaymentResponse.FromDomain(payment, payee));
	}

	private static async Task<IResult> RecordEventAsync(
		string token,
		RecordPaymentEventRequest request,
		PublicPaymentService publicPayments,
		CancellationToken cancellationToken
	)
	{
		var outcome = await publicPayments.RecordEventAsync(
			token,
			request.Kind,
			request.Method,
			cancellationToken
		);

		// Nothing is echoed back: the payer has no use for it, and a body
		// would be one more thing to keep from leaking.
		return outcome.Result switch
		{
			LinkEventResult.Recorded => TypedResults.NoContent(),
			LinkEventResult.NotFound => TypedResults.NotFound(),
			_ => ApiProblem.Invalid(outcome.Problem),
		};
	}
}
