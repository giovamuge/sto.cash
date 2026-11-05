using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Payments;
using StoCash.Application.Validation;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence.Auth;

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

		group.MapPost("/", CreateAsync).RequireVerifiedEmail();
		group.MapGet("/", ListAsync);
		group.MapGet("/{id:guid}", GetAsync);
		group.MapPost("/{id:guid}/confirm-paid", ConfirmPaidAsync);
		group.MapPost("/{id:guid}/dismiss-review", DismissReviewAsync);
		group.MapGet("/{id:guid}/activity", ActivityAsync);
		group.MapPost("/{id:guid}/mark-paid", MarkPaidAsync);
		group.MapGet("/{id:guid}/notices", NoticesAsync);

		return app;
	}

	private static async Task<IResult> CreateAsync(
		CreatePaymentRequest request,
		ClaimsPrincipal principal,
		PaymentService paymentService,
		UserStore users,
		CancellationToken cancellationToken
	)
	{
		var userId = principal.RequireUserId();

		// The callback is configured once in settings and inherited from there.
		// A per-payment URL still wins when one is sent, so an integration that
		// needs to route a particular payment elsewhere is not forced through
		// the account-wide setting.
		var callbackUrl = request.CallbackUrl;

		if (string.IsNullOrWhiteSpace(callbackUrl))
		{
			callbackUrl = (
				await users.FindByIdAsync(userId, cancellationToken)
			)?.DefaultCallbackUrl;
		}

		var created = await Validated.RunAsync(() =>
			paymentService.CreateAsync(
				userId,
				request.Amount,
				request.Currency,
				request.ExpectedPayerIban,
				callbackUrl,
				request.PayoutAccountId,
				request.PayerName,
				request.Description,
				request.ToCollection(),
				cancellationToken
			)
		);

		return created.IsValid
			? TypedResults.Created(
				$"/payments/{created.Value!.Id}",
				PaymentResponse.FromDomain(created.Value)
			)
			: ApiProblem.Invalid(created.Problem);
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
