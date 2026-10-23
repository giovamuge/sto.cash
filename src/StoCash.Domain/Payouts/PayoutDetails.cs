namespace StoCash.Domain.Payouts;

/// <summary>
/// The ways a payer can reach one payout account, exactly as a caller supplied
/// them — raw, untrimmed, possibly pasted as a whole profile URL.
///
/// One value carries every method so that creating and editing an account go
/// through the same normalization and the same rules. Two parameter lists that
/// had to be kept in step is how the edit path would come to accept an IBAN
/// the create path refuses.
/// </summary>
public sealed record PayoutDetails(
	string? Iban = null,
	string? HolderName = null,
	string? Bic = null,
	string? PayPalHandle = null,
	string? SatispayHandle = null,
	string? RevolutHandle = null
);
