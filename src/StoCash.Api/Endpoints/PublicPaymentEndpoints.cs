using Microsoft.EntityFrameworkCore;
using StoCash.Api.Contracts;
using StoCash.Application.Payouts;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;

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
		StoCashDbContext db,
		PayoutAccountService payouts
	)
	{
		var payment = await FindAsync(token, db);
		if (payment is null)
		{
			return TypedResults.NotFound();
		}

		// Null when the owner has configured no payout account yet: the page
		// still shows the amount and the reference, just no way to pay from it.
		var payee = await payouts.ResolveForPaymentAsync(
			payment.OwnerUserId,
			payment.PayoutAccountId
		);

		return TypedResults.Ok(PublicPaymentResponse.FromDomain(payment, payee));
	}

	private static async Task<IResult> RecordEventAsync(
		string token,
		RecordPaymentEventRequest request,
		StoCashDbContext db,
		TimeProvider timeProvider
	)
	{
		var payment = await FindAsync(token, db);
		if (payment is null)
		{
			return TypedResults.NotFound();
		}

		PaymentLinkEvent recorded;
		try
		{
			recorded = PaymentLinkEvent.Record(
				payment.Id,
				request.Kind,
				timeProvider.GetUtcNow(),
				request.Method
			);
		}
		catch (ArgumentException ex)
		{
			return TypedResults.BadRequest(new { error = ex.Message });
		}

		// Past the ceiling the event is dropped, and the answer is the same: the
		// payer cannot tell, and has no use for telling. Two requests racing at
		// the limit may both get in; the ceiling is for abuse, not for counting.
		var kept = await db.PaymentLinkEvents.CountAsync(link => link.PaymentId == payment.Id);
		if (kept < PaymentLinkEvent.MaxPerPayment)
		{
			db.PaymentLinkEvents.Add(recorded);
			await db.SaveChangesAsync();
		}

		// Nothing is echoed back: the payer has no use for it, and a body
		// would be one more thing to keep from leaking.
		return TypedResults.NoContent();
	}

	private static async Task<Payment?> FindAsync(string token, StoCashDbContext db)
	{
		var normalized = Normalize(token);

		if (normalized.Length == 0)
		{
			return null;
		}

		// An unknown token and a token belonging to someone else are the same
		// answer, because from out here they are the same thing.
		return await db
			.Payments.AsNoTracking()
			.SingleOrDefaultAsync(candidate => candidate.Token == normalized);
	}

	/// <summary>
	/// Tokens are stored dash-free and upper case, but they are displayed as
	/// PAY-X7K29Q4M and retyped by humans. Accepting either form here is the
	/// same normalization the email parser already applies before matching.
	/// </summary>
	private static string Normalize(string token) =>
		token.Replace("-", "", StringComparison.Ordinal).Trim().ToUpperInvariant();
}
