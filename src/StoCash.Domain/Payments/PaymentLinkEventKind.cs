namespace StoCash.Domain.Payments;

/// <summary>
/// What a payer did on the payment page. Kept deliberately coarse: each value
/// answers a question the owner actually has, and nothing finer would be
/// recordable about someone who never agreed to be observed.
/// </summary>
public enum PaymentLinkEventKind
{
	/// <summary>The page was rendered — the link reached someone.</summary>
	Opened = 0,

	/// <summary>A payment method was chosen. Carries which one.</summary>
	MethodSelected = 1,

	/// <summary>The reference token was copied to the clipboard.</summary>
	TokenCopied = 2,
}
