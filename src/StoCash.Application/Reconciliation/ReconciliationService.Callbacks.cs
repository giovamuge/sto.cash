using StoCash.Domain.Payments;

namespace StoCash.Application.Reconciliation;

/// <summary>
/// Announcing a reconciliation to the integrator that asked to hear about it.
/// Split from the matching rules because it is a consequence of a match, not
/// one of the conditions for it — and because a failure here must never look
/// like a failure to reconcile.
/// </summary>
public sealed partial class ReconciliationService
{
	private async Task NotifyCallbackAsync(Payment payment, CancellationToken cancellationToken)
	{
		if (!await callbackNotifier.NotifyAsync(payment, cancellationToken))
		{
			return;
		}

		payment.MarkCallbackNotified(timeProvider.GetUtcNow());
		await dbContext.SaveChangesAsync(cancellationToken);
	}
}
