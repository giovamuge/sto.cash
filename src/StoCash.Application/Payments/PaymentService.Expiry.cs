using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Payments;

/// <summary>Marking the requests nobody paid in time.</summary>
public sealed partial class PaymentService
{
	/// <summary>
	/// Every pending request past its deadline becomes Expired, in one
	/// statement. Without this a request nobody touched stayed Pending for
	/// ever: it became Expired only when a notification happened to reach it.
	///
	/// Past its deadline is the negation of <see cref="Payment.IsOpenAt"/> for
	/// now: a request is still open at its deadline itself. Only Pending ones
	/// are marked; a request waiting for the owner (NeedsReview) is waiting for
	/// a person, not for time.
	///
	/// Marking does not close the door on late news. Money the bank sent before
	/// the deadline still settles an Expired request, judged by when the bank
	/// sent it (<see cref="Payment.IsOpenAt"/>), never by when this ran.
	///
	/// Each one that has a callback URL owes the integrator a payment.expired
	/// event, queued in the same statement as <see cref="Payment"/> would
	/// queue it one row at a time.
	///
	/// A bulk update bypasses <see cref="RowVersionInterceptor"/>, so the row
	/// version is bumped here: a writer that loaded the row as Pending then
	/// loses, and is judged again against the row as it is now.
	/// </summary>
	public Task<int> ExpireOverdueAsync(CancellationToken cancellationToken = default)
	{
		var now = timeProvider.GetUtcNow();

		return dbContext
			.Payments.Where(payment =>
				payment.Status == PaymentStatus.Pending && payment.ExpiresAt < now
			)
			.ExecuteUpdateAsync(
				set =>
					set.SetProperty(payment => payment.Status, PaymentStatus.Expired)
						.SetProperty(
							payment => payment.CallbackEvent,
							payment =>
								payment.CallbackUrl != null && payment.CallbackUrl != ""
									? PaymentEventType.Expired
									: payment.CallbackEvent
						)
						.SetProperty(
							payment => payment.CallbackSequence,
							payment =>
								payment.CallbackUrl != null && payment.CallbackUrl != ""
									? payment.CallbackSequence + 1
									: payment.CallbackSequence
						)
						.SetProperty(
							payment => payment.CallbackQueuedAt,
							payment =>
								payment.CallbackUrl != null && payment.CallbackUrl != ""
									? now
									: payment.CallbackQueuedAt
						)
						.SetProperty(
							payment => payment.CallbackAttemptsLeft,
							payment =>
								payment.CallbackUrl != null && payment.CallbackUrl != ""
									? Payment.MaxCallbackAttempts
									: payment.CallbackAttemptsLeft
						)
						.SetProperty(
							payment =>
								EF.Property<long>(payment, RowVersionInterceptor.PropertyName),
							payment =>
								EF.Property<long>(payment, RowVersionInterceptor.PropertyName) + 1
						),
				cancellationToken
			);
	}
}
