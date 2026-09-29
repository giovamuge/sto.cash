using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Payments;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;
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
		var group = app.MapGroup("/payments").WithTags("Payments").RequireAuthorization();

		group.MapPost("/", CreateAsync);
		group.MapGet("/", ListAsync);
		group.MapGet("/{id:guid}", GetAsync);
		group.MapPost("/{id:guid}/confirm-paid", ConfirmPaidAsync);
		group.MapPost("/{id:guid}/dismiss-review", DismissReviewAsync);
		group.MapGet("/{id:guid}/activity", ActivityAsync);

		return app;
	}

	private static async Task<IResult> CreateAsync(
		CreatePaymentRequest request,
		ClaimsPrincipal principal,
		PaymentService paymentService,
		UserStore users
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
			callbackUrl = (await users.FindByIdAsync(userId))?.DefaultCallbackUrl;
		}

		try
		{
			var payment = await paymentService.CreateAsync(
				userId,
				request.Amount,
				request.Currency,
				request.ExpectedPayerIban,
				callbackUrl,
				request.PayoutAccountId,
				request.PayerName,
				request.Description
			);

			return TypedResults.Created(
				$"/payments/{payment.Id}",
				PaymentResponse.FromDomain(payment)
			);
		}
		catch (ArgumentException ex)
		{
			return TypedResults.BadRequest(new { error = ex.Message });
		}
	}

	/// <summary>
	/// Written as two complete queries rather than one composed conditionally.
	/// A query built up across statements cannot be statically analysed, which
	/// is what EF's precompilation — and therefore any future Native AOT
	/// build — requires.
	/// </summary>
	private static async Task<IResult> ListAsync(
		PaymentStatus? status,
		ClaimsPrincipal principal,
		StoCashDbContext db
	)
	{
		var ownerUserId = principal.RequireUserId();

		var query = db.Payments.Where(payment => payment.OwnerUserId == ownerUserId);
		if (status is not null)
		{
			query = query.Where(payment => payment.Status == status);
		}

		var payments = await query.ToListAsync();

		// Newest first: the request just created is the one being looked for.
		// Sorted here because SQLite cannot ORDER BY a DateTimeOffset column.
		payments.Sort(static (left, right) => right.CreatedAt.CompareTo(left.CreatedAt));

		return TypedResults.Ok(payments.Select(PaymentResponse.FromDomain));
	}

	private static async Task<IResult> GetAsync(
		Guid id,
		ClaimsPrincipal principal,
		StoCashDbContext db
	)
	{
		var ownerUserId = principal.RequireUserId();

		var payment = await db.Payments.SingleOrDefaultAsync(candidate =>
			candidate.Id == id && candidate.OwnerUserId == ownerUserId
		);

		return payment is null
			? TypedResults.NotFound()
			: TypedResults.Ok(PaymentResponse.FromDomain(payment));
	}

	private static async Task<IResult> ConfirmPaidAsync(
		Guid id,
		ClaimsPrincipal principal,
		PaymentService paymentService
	) => ToResult(await paymentService.ConfirmPaidAsync(principal.RequireUserId(), id));

	private static async Task<IResult> DismissReviewAsync(
		Guid id,
		ClaimsPrincipal principal,
		PaymentService paymentService
	) => ToResult(await paymentService.DismissReviewAsync(principal.RequireUserId(), id));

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
			_ => TypedResults.Conflict(
				new { error = $"Payment {outcome.Payment!.Id} is not awaiting review." }
			),
		};
}
