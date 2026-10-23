namespace StoCash.Domain.Payouts;

/// <summary>
/// ISO 13616 mod-97 check. Applied to accounts money is paid <i>into</i>, where
/// a single mistyped digit sends a payer to a bank that rejects the transfer —
/// or, worse, to someone else. The parser's <see cref="Payments.Iban"/> stays
/// shape-only on purpose: a notification is evidence to be read as it is, not
/// input to be corrected.
///
/// Computed digit by digit over the span, moving the first four characters to
/// the end and expanding letters to two digits on the fly, so validating costs
/// no allocation at all.
/// </summary>
public static class IbanChecksum
{
	/// <param name="normalized">Uppercase, space-free, already shape-checked.</param>
	public static bool IsValid(ReadOnlySpan<char> normalized)
	{
		if (normalized.Length < 5)
		{
			return false;
		}

		var remainder = 0;
		for (var index = 0; index < normalized.Length; index++)
		{
			var character = normalized[(index + 4) % normalized.Length];
			if (character is >= '0' and <= '9')
			{
				remainder = ((remainder * 10) + (character - '0')) % 97;
			}
			else if (character is >= 'A' and <= 'Z')
			{
				remainder = ((remainder * 100) + (character - 'A' + 10)) % 97;
			}
			else
			{
				return false;
			}
		}

		return remainder == 1;
	}
}
