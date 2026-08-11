namespace StoCash.Application.Reconciliation;

public readonly record struct ReconciliationResult(ReconciliationOutcome Outcome, Guid? PaymentId);
