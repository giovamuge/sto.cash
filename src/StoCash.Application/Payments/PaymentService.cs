using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Payments;

/// <summary>
/// Creates payments and applies manual review decisions.
///
/// Review actions return a <see cref="PaymentReviewOutcome"/> instead of
/// throwing: "this payment is not awaiting review" is a routine, caller-
/// driven condition that maps to an HTTP status, not an exceptional one.
/// </summary>
public sealed class PaymentService(
	StoCashDbContext dbContext,
	TimeProvider timeProvider,
	IOptions<PaymentOptions> options
)
{
	private const int MaxTokenGenerationAttempts = 5;

	/// <summary>
	/// Cached as static delegates so routing a review action through the
	/// shared helper below costs no closure allocation per call.
	/// </summary>
	private static readonly Func<Payment, DateTimeOffset, bool> ConfirmTransition = static (
		payment,
		now
	) => payment.ConfirmPaid(now);

	private static readonly Func<Payment, DateTimeOffset, bool> DismissTransition = static (
		payment,
		now
	) => payment.DismissReview(now);

	public async Task<Payment> CreateAsync(
		decimal amount,
		string currency,
		string? expectedPayerIban = null,
		CancellationToken cancellationToken = default
	)
	{
		var token = await GenerateUniqueTokenAsync(cancellationToken);
		var now = timeProvider.GetUtcNow();

		var payment = Payment.Create(
			amount,
			currency,
			token,
			now,
			options.Value.Expiration,
			expectedPayerIban
		);

		dbContext.Payments.Add(payment);
		await dbContext.SaveChangesAsync(cancellationToken);

		return payment;
	}

	/// <summary>Manually confirms a NeedsReview payment as Paid.</summary>
	public Task<PaymentReviewOutcome> ConfirmPaidAsync(
		Guid id,
		CancellationToken cancellationToken = default
	) => ApplyReviewAsync(id, ConfirmTransition, cancellationToken);

	/// <summary>
	/// Dismisses a NeedsReview payment back to Pending (or Expired, if past
	/// its expiry by now).
	/// </summary>
	public Task<PaymentReviewOutcome> DismissReviewAsync(
		Guid id,
		CancellationToken cancellationToken = default
	) => ApplyReviewAsync(id, DismissTransition, cancellationToken);

	private async Task<PaymentReviewOutcome> ApplyReviewAsync(
		Guid id,
		Func<Payment, DateTimeOffset, bool> transition,
		CancellationToken cancellationToken
	)
	{
		var payment = await dbContext.Payments.SingleOrDefaultAsync(
			candidate => candidate.Id == id,
			cancellationToken
		);

		if (payment is null)
		{
			return PaymentReviewOutcome.NotFound();
		}

		if (!transition(payment, timeProvider.GetUtcNow()))
		{
			return PaymentReviewOutcome.NotAwaitingReview(payment);
		}

		await dbContext.SaveChangesAsync(cancellationToken);
		return PaymentReviewOutcome.Applied(payment);
	}

	private async Task<string> GenerateUniqueTokenAsync(CancellationToken cancellationToken)
	{
		for (var attempt = 0; attempt < MaxTokenGenerationAttempts; attempt++)
		{
			var candidate = PaymentTokenGenerator.Generate();
			var exists = await dbContext.Payments.AnyAsync(
				payment => payment.Token == candidate,
				cancellationToken
			);

			if (!exists)
			{
				return candidate;
			}
		}

		throw new InvalidOperationException("Failed to generate a unique payment token.");
	}
}
