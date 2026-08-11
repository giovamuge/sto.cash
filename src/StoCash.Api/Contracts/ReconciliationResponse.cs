using StoCash.Application.Reconciliation;

namespace StoCash.Api.Contracts;

public sealed record ReconciliationResponse(ReconciliationOutcome Outcome, Guid? PaymentId)
{
	public static ReconciliationResponse FromResult(ReconciliationResult result) =>
		new(result.Outcome, result.PaymentId);
}
