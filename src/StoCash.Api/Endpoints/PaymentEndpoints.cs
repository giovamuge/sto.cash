using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Identity;
using StoCash.Application.Payments;
using StoCash.Domain.Payments;

namespace StoCash.Api.Endpoints;

/// <summary>
/// Every route here is scoped to the caller's own payments, and the owner is
/// part of each query rather than a check bolted on afterwards: someone else's
/// payment then reads as "not found", which is what it should look like.
/// </summary>
public static partial class PaymentEndpoints
{
	public static IEndpointRouteBuilder MapPaymentEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/payments")
			.WithTags("Payments")
			.RequireAuthorization()
			.RequireScope(ApiScopes.Payments);

		// A test-mode key reaches these four, on test payments only.
		group.MapPost("/", CreateAsync).RequireVerifiedEmail().AllowTestMode();
		group.MapGet("/", ListAsync).AllowTestMode();
		group.MapGet("/{id:guid}", GetAsync).AllowTestMode();
		group.MapPost("/{id:guid}/simulate", SimulateAsync).AllowTestMode();
		group.MapPost("/{id:guid}/confirm-paid", ConfirmPaidAsync);
		group.MapPost("/{id:guid}/dismiss-review", DismissReviewAsync);
		group.MapGet("/{id:guid}/activity", ActivityAsync);
		group.MapPost("/{id:guid}/mark-paid", MarkPaidAsync);
		group.MapGet("/{id:guid}/notices", NoticesAsync);

		return app;
	}

	private static async Task<IResult> GetAsync(
		Guid id,
		ClaimsPrincipal principal,
		PaymentService paymentService,
		CancellationToken cancellationToken
	)
	{
		var payment = await paymentService.GetAsync(
			principal.RequireUserId(),
			id,
			principal.IsTestMode(),
			cancellationToken
		);

		return payment is null
			? TypedResults.NotFound()
			: TypedResults.Ok(PaymentResponse.FromDomain(payment));
	}

	private static async Task<IResult> ConfirmPaidAsync(
		Guid id,
		ClaimsPrincipal principal,
		PaymentService paymentService,
		CancellationToken cancellationToken
	) =>
		ToResult(
			await paymentService.ConfirmPaidAsync(principal.RequireUserId(), id, cancellationToken)
		);

	private static async Task<IResult> DismissReviewAsync(
		Guid id,
		ClaimsPrincipal principal,
		PaymentService paymentService,
		CancellationToken cancellationToken
	) =>
		ToResult(
			await paymentService.DismissReviewAsync(
				principal.RequireUserId(),
				id,
				cancellationToken
			)
		);

	/// <summary>
	/// Maps the review outcome to a status code. The service reports "not
	/// awaiting review" as a value rather than throwing, so this stays a plain
	/// mapping instead of a catch block.
	/// </summary>
	private static IResult ToResult(PaymentReviewOutcome outcome) =>
		outcome.Result switch
		{
			PaymentReviewResult.Applied => TypedResults.Ok(
				PaymentResponse.FromDomain(outcome.Payment!)
			),
			PaymentReviewResult.NotFound => TypedResults.NotFound(),
			_ => ApiProblem.Conflict(
				"not_awaiting_review",
				$"Payment {outcome.Payment!.Id} is not awaiting review."
			),
		};
}
