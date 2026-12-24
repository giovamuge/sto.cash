using StoCash.Api.Contracts;
using StoCash.Application.Codes;
using StoCash.Domain.Codes;

namespace StoCash.Api.Endpoints;

/// <summary>
/// <c>sto.cash/{slug}/{code}</c> as an anonymous visitor reaches it: read the
/// price, then ask for a payment of it and go to its payer page.
///
/// Asking writes a row, anonymously, so it has a limit of its own on top of the
/// code's cap on unpaid payments. Reading shares the payer-view limit.
/// </summary>
public static class PublicCodeEndpoints
{
	/// <summary>Named so EdgeServiceCollectionExtensions can configure the limiter for it.</summary>
	public const string RateLimitPolicy = "code-checkout";

	public static IEndpointRouteBuilder MapPublicCodeEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/u/{slug}/codes").WithTags("Public").AllowAnonymous();

		group
			.MapGet("/{code}", GetAsync)
			.RequireRateLimiting(PublicPaymentEndpoints.RateLimitPolicy);
		group.MapPost("/{code}/payments", RequestAsync).RequireRateLimiting(RateLimitPolicy);

		return app;
	}

	private static async Task<IResult> GetAsync(
		string slug,
		string code,
		PaymentCodeCheckout checkout,
		CancellationToken cancellationToken
	)
	{
		var found = await checkout.FindAsync(slug, code, cancellationToken);
		return found is null
			? TypedResults.NotFound()
			: TypedResults.Ok(PublicCodeResponse.FromDomain(found));
	}

	private static async Task<IResult> RequestAsync(
		string slug,
		string code,
		RequestCodePaymentRequest request,
		PaymentCodeCheckout checkout,
		CancellationToken cancellationToken
	)
	{
		var result = await checkout.RequestAsync(
			slug,
			code,
			request.ToRequest(),
			cancellationToken
		);

		return result.Status switch
		{
			CodeCheckoutStatus.Ready => TypedResults.Ok(
				new CodePaymentResponse(result.Payment!.Token)
			),
			CodeCheckoutStatus.Invalid => ApiProblem.Invalid(result.Problem),
			CodeCheckoutStatus.Unavailable => ApiProblem.Conflict(
				result.Availability switch
				{
					CodeAvailability.Expired => "code_expired",
					CodeAvailability.SoldOut => "code_sold_out",
					_ => "code_inactive",
				},
				"This link is not taking payments."
			),
			CodeCheckoutStatus.Busy => ApiProblem.Conflict(
				"code_busy",
				"This link has too many unpaid requests; try again later."
			),
			_ => TypedResults.NotFound(),
		};
	}
}
