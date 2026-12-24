namespace StoCash.Domain.Payments;

/// <summary>
/// What proved a payment was settled: a field on the payment, never a state
/// (docs/PRODUCT.md §4).
/// </summary>
public enum SettlementEvidence
{
	/// <summary>A bank notification email: indirect, the bank sent mail.</summary>
	Email = 1,

	/// <summary>The account's own transactions, read over PSD2: direct, the bank's ledger.</summary>
	Bank = 2,

	/// <summary>The owner's word: confirm-paid, mark-paid.</summary>
	Manual = 3,
}
