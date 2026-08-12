namespace StoCash.Api.Contracts;

/// <param name="Amount">Positive amount to reconcile.</param>
/// <param name="Currency">ISO code; normalized to upper case.</param>
/// <param name="ExpectedPayerIban">
/// Optional. Lets a notification that carries no token still match by IBAN.
/// </param>
/// <param name="CallbackUrl">
/// Optional http(s) URL called once this payment is reconciled. May contain
/// {paymentId}, {token}, {amount}, {currency}, {status}, {paidAt} and
/// {ownerUserId} placeholders, each percent-encoded on substitution. Anything
/// else in the URL is passed through untouched, so a secret placed in the
/// query string arrives as written.
/// </param>
public sealed record CreatePaymentRequest(
	decimal Amount,
	string Currency,
	string? ExpectedPayerIban = null,
	string? CallbackUrl = null
);
