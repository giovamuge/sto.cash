using Microsoft.EntityFrameworkCore;
using StoCash.Application.Payments;
using StoCash.Application.Plans;
using StoCash.Application.Validation;
using StoCash.Domain.Codes;
using StoCash.Domain.Payments;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Codes;

/// <summary>
/// What an anonymous visitor to <c>sto.cash/{slug}/{code}</c> can do: read
/// the code, and ask for a payment of it.
///
/// A profile's security code does not apply here: the owner shared this link
/// on purpose, and what it opens is one price, not the list of accounts.
/// </summary>
public sealed partial class PaymentCodeCheckout(
	StoCashDbContext dbContext,
	PaymentService payments,
	PlanService plans,
	TimeProvider timeProvider
)
{
	public async Task<PublicCode?> FindAsync(
		string slug,
		string code,
		CancellationToken cancellationToken = default
	)
	{
		var found = await LoadAsync(slug, code, tracked: false, cancellationToken);
		return found is var (profile, paymentCode)
			? new PublicCode(
				profile,
				paymentCode,
				paymentCode.AvailabilityAt(timeProvider.GetUtcNow())
			)
			: null;
	}

	/// <summary>
	/// Creates the payment, or returns the one this reference already has. The
	/// request is validated in full before the code counts it, so a malformed
	/// link cannot use up a code that has a limit.
	/// </summary>
	public async Task<CodeCheckoutResult> RequestAsync(
		string slug,
		string code,
		CodePaymentRequest request,
		CancellationToken cancellationToken = default
	)
	{
		if (
			await LoadAsync(slug, code, tracked: true, cancellationToken)
			is not var (_, paymentCode)
		)
		{
			return new CodeCheckoutResult(CodeCheckoutStatus.NotFound);
		}

		var reference = request.Reference?.Trim();
		if (
			!string.IsNullOrEmpty(reference)
			&& await FindByReferenceAsync(paymentCode.Id, reference, cancellationToken)
				is { } existing
		)
		{
			return new CodeCheckoutResult(CodeCheckoutStatus.Ready, existing);
		}

		var now = timeProvider.GetUtcNow();
		if (paymentCode.AvailabilityAt(now) is var availability and not CodeAvailability.Available)
		{
			return new CodeCheckoutResult(
				CodeCheckoutStatus.Unavailable,
				Availability: availability
			);
		}

		if (paymentCode.AmountFor(request.Quantity) is not { } amount)
		{
			return Invalid($"The quantity must be between 1 and {paymentCode.MaxQuantity}.");
		}

		// The owner's plan has used this month's requests: to the visitor that
		// is the same as a link with too many unpaid ones, try again later.
		if (
			await CountPendingAsync(paymentCode.Id, cancellationToken) >= PaymentCode.MaxPending
			|| await plans.PaymentsLeftAsync(paymentCode.OwnerUserId, cancellationToken) == 0
		)
		{
			return new CodeCheckoutResult(CodeCheckoutStatus.Busy);
		}

		var added = await Validated.RunAsync(() =>
			payments.AddAsync(
				paymentCode.OwnerUserId,
				amount,
				paymentCode.Currency,
				payoutAccountId: paymentCode.PayoutAccountId,
				payerName: request.PayerName,
				description: Describe(paymentCode, request.Quantity),
				// The address is for the owner to read back; a link typed by
				// anyone must never make sto.cash write to it.
				collection: new PaymentCollection(
					PayerEmail: request.PayerEmail,
					RemindersEnabled: false,
					PaymentCodeId: paymentCode.Id,
					Reference: reference
				),
				cancellationToken: cancellationToken
			)
		);

		return added.IsValid
			? await IssueAsync(paymentCode, added.Value!, now, cancellationToken)
			: Invalid(added.Problem!);
	}
}
