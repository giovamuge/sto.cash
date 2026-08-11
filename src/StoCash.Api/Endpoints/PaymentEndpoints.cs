using Microsoft.EntityFrameworkCore;
using StoCash.Api.Contracts;
using StoCash.Application.Payments;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Api.Endpoints;

public static class PaymentEndpoints
{
	public static IEndpointRouteBuilder MapPaymentEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/payments").WithTags("Payments");

		group.MapPost("/", CreateAsync);
		group.MapGet("/", ListAsync);
		group.MapGet("/{id:guid}", GetAsync);
		group.MapPost("/{id:guid}/confirm-paid", ConfirmPaidAsync);
		group.MapPost("/{id:guid}/dismiss-review", DismissReviewAsync);

		return app;
	}

	private static async Task<IResult> CreateAsync(
		CreatePaymentRequest request,
		PaymentService paymentService
	)
	{
		try
		{
			var payment = await paymentService.CreateAsync(
				request.Amount,
				request.Currency,
				request.ExpectedPayerIban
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

	private static async Task<IResult> ListAsync(PaymentStatus? status, StoCashDbContext db)
	{
		var query = db.Payments.AsQueryable();
		if (status is not null)
		{
			query = query.Where(payment => payment.Status == status);
		}

		var payments = await query.ToListAsync();
		return TypedResults.Ok(payments.Select(PaymentResponse.FromDomain));
	}

	private static async Task<IResult> GetAsync(Guid id, StoCashDbContext db)
	{
		var payment = await db.Payments.SingleOrDefaultAsync(candidate => candidate.Id == id);

		return payment is null
			? TypedResults.NotFound()
			: TypedResults.Ok(PaymentResponse.FromDomain(payment));
	}

	private static async Task<IResult> ConfirmPaidAsync(Guid id, PaymentService paymentService) =>
		ToResult(await paymentService.ConfirmPaidAsync(id));

	private static async Task<IResult> DismissReviewAsync(Guid id, PaymentService paymentService) =>
		ToResult(await paymentService.DismissReviewAsync(id));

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
