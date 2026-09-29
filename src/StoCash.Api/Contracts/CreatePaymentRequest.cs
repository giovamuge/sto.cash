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
/// <param name="PayoutAccountId">
/// Optional. Which account the payer should send money to; omit to use the
/// owner's default.
/// </param>
/// <param name="PayerName">
/// Optional label naming who owes this, for the owner's own ledger. Never
/// shown to the payer. Used at most to break a tie between candidates that
/// already agree on amount or IBAN — never to identify or settle a payment on
/// its own.
/// </param>
/// <param name="Description">
/// Optional, up to 140 characters: what the payment is for. Shown to the
/// payer on /pay/{token}, never used for matching.
/// </param>
public sealed record CreatePaymentRequest(
	decimal Amount,
	string Currency,
	string? ExpectedPayerIban = null,
	string? CallbackUrl = null,
	Guid? PayoutAccountId = null,
	string? PayerName = null,
	string? Description = null
);
