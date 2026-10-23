using StoCash.Domain.Internal;

namespace StoCash.Domain.Payouts;

/// <summary>
/// Turning what a user pasted into the values an account stores, and the two
/// rules every account obeys: an IBAN needs a holder name, and an account needs
/// at least one way to be paid.
/// </summary>
public sealed partial class PayoutAccount
{
	private static PayoutDetails Normalize(PayoutDetails details)
	{
		// Qualified: the Iban property shadows the Payments.Iban helper class.
		var iban = Payments.Iban.NormalizeOptional(details.Iban, nameof(details.Iban));
		if (iban is not null && !IbanChecksum.IsValid(iban))
		{
			throw new ArgumentException("IBAN check digits are wrong.", nameof(details.Iban));
		}

		var holder = TextNormalization.TrimToNull(details.HolderName);
		if (iban is not null && holder is null)
		{
			throw new ArgumentException(
				"An account holder name is required alongside an IBAN.",
				nameof(details.HolderName)
			);
		}

		var normalized = new PayoutDetails(
			iban,
			// A holder or BIC with no IBAN is meaningless, and would keep a
			// deleted bank method half-alive on an account edited to PayPal.
			iban is null
				? null
				: holder,
			iban is null ? null : TextNormalization.TrimToNull(details.Bic)?.ToUpperInvariant(),
			NormalizeHandle(details.PayPalHandle),
			NormalizeHandle(details.SatispayHandle),
			NormalizeHandle(details.RevolutHandle)
		);

		if (
			normalized.Iban is null
			&& normalized.PayPalHandle is null
			&& normalized.SatispayHandle is null
			&& normalized.RevolutHandle is null
		)
		{
			throw new ArgumentException(
				"A payout account must carry at least one way to be paid.",
				nameof(details)
			);
		}

		return normalized;
	}

	/// <summary>
	/// Accepts what people actually paste — a bare handle, an @handle, or the
	/// whole profile URL, query string and trailing slash included — and keeps
	/// only the handle.
	/// </summary>
	private static string? NormalizeHandle(string? value)
	{
		var trimmed = TextNormalization.TrimToNull(value);
		if (trimmed is null)
		{
			return null;
		}

		var span = trimmed.AsSpan();

		var query = span.IndexOfAny('?', '#');
		if (query >= 0)
		{
			span = span[..query];
		}

		span = span.TrimEnd('/');

		var lastSlash = span.LastIndexOf('/');
		if (lastSlash >= 0)
		{
			span = span[(lastSlash + 1)..];
		}

		span = span.TrimStart('@').Trim();
		return span.IsEmpty ? null : span.ToString();
	}
}
