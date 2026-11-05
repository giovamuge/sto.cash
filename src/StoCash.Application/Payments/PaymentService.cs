using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Application.Security;
using StoCash.Application.Validation;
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
public sealed partial class PaymentService(
	StoCashDbContext dbContext,
	TimeProvider timeProvider,
	IOptions<PaymentOptions> options
)
{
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

	/// <summary>The same, with input a domain guard refuses returned as a result instead of thrown.</summary>
	public Task<Validated<Payment>> TryCreateAsync(
		Guid ownerUserId,
		decimal amount,
		string currency,
		string? expectedPayerIban = null,
		string? callbackUrl = null,
		Guid? payoutAccountId = null,
		string? payerName = null,
		string? description = null,
		PaymentCollection? collection = null,
		CancellationToken cancellationToken = default
	) =>
		Validated.RunAsync(() =>
			CreateAsync(
				ownerUserId,
				amount,
				currency,
				expectedPayerIban,
				callbackUrl,
				payoutAccountId,
				payerName,
				description,
				collection,
				cancellationToken
			)
		);

	public async Task<Payment> CreateAsync(
		Guid ownerUserId,
		decimal amount,
		string currency,
		string? expectedPayerIban = null,
		string? callbackUrl = null,
		Guid? payoutAccountId = null,
		string? payerName = null,
		string? description = null,
		PaymentCollection? collection = null,
		CancellationToken cancellationToken = default
	)
	{
		var token = await GenerateUniqueTokenAsync(cancellationToken);
		var now = timeProvider.GetUtcNow();

		var payment = Payment.Create(
			ownerUserId,
			amount,
			currency,
			token,
			now,
			ExpirationFor(collection?.DueDate, now),
			expectedPayerIban,
			callbackUrl,
			payoutAccountId,
			payerName,
			description
		);

		if (collection is not null)
		{
			payment.AttachCollection(collection);
		}

		dbContext.Payments.Add(payment);
		await dbContext.SaveChangesAsync(cancellationToken);

		return payment;
	}

	/// <summary>Manually confirms a NeedsReview payment as Paid.</summary>
	public Task<PaymentReviewOutcome> ConfirmPaidAsync(
		Guid ownerUserId,
		Guid id,
		CancellationToken cancellationToken = default
	) => ApplyReviewAsync(ownerUserId, id, ConfirmTransition, cancellationToken);

	/// <summary>
	/// Dismisses a NeedsReview payment back to Pending (or Expired, if past
	/// its expiry by now).
	/// </summary>
	public Task<PaymentReviewOutcome> DismissReviewAsync(
		Guid ownerUserId,
		Guid id,
		CancellationToken cancellationToken = default
	) => ApplyReviewAsync(ownerUserId, id, DismissTransition, cancellationToken);

	/// <summary>
	/// The owner is part of the lookup rather than checked afterwards, so a
	/// payment belonging to someone else is indistinguishable from one that
	/// does not exist — confirming another account's payment is not something
	/// an id alone may do.
	/// </summary>
	private async Task<PaymentReviewOutcome> ApplyReviewAsync(
		Guid ownerUserId,
		Guid id,
		Func<Payment, DateTimeOffset, bool> transition,
		CancellationToken cancellationToken
	)
	{
		var payment = await dbContext.Payments.SingleOrDefaultAsync(
			candidate => candidate.Id == id && candidate.OwnerUserId == ownerUserId,
			cancellationToken
		);

		if (payment is null)
		{
			return PaymentReviewOutcome.NotFound();
		}

		// Judged again against the current row when the worker changed it
		// meanwhile: confirming a payment it has just settled is no longer a
		// review to apply, and says so.
		var now = timeProvider.GetUtcNow();
		return await dbContext.SaveResolvingConflictsAsync(
			payment,
			() => transition(payment, now),
			cancellationToken
		)
			? PaymentReviewOutcome.Applied(payment)
			: PaymentReviewOutcome.NotAwaitingReview(payment);
	}

	private Task<string> GenerateUniqueTokenAsync(CancellationToken cancellationToken) =>
		UniqueCode.GenerateAsync(
			PaymentTokenGenerator.Generate,
			(candidate, ct) =>
				dbContext.Payments.AnyAsync(payment => payment.Token == candidate, ct),
			"payment token",
			cancellationToken
		);
}
