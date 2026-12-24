using StoCash.Domain.Payments;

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
/// <param name="DueDate">
/// Optional. When the payment falls due; reminders and overdue notices are
/// timed from it, and the payment stays payable for a grace period after.
/// </param>
/// <param name="PayerEmail">Optional. Where the request and its reminders go.</param>
/// <param name="Reminders">
/// Email the payer the request, a reminder and overdue notices. Needs a
/// PayerEmail; ignored without one.
/// </param>
/// <param name="Reference">
/// Optional, up to 100 characters: your own id for what is being paid (an
/// order, a form response). Echoed in every response and webhook; never used
/// to match a transfer.
/// </param>
/// <param name="Metadata">
/// Optional: up to 20 string pairs of your own, echoed in every response and
/// webhook. Keys 1–40 letters, digits, '_', '-' or '.'; values up to 500
/// characters.
/// </param>
public sealed record CreatePaymentRequest(
	decimal Amount,
	string Currency,
	string? ExpectedPayerIban = null,
	string? CallbackUrl = null,
	Guid? PayoutAccountId = null,
	string? PayerName = null,
	string? Description = null,
	DateOnly? DueDate = null,
	string? PayerEmail = null,
	bool Reminders = true,
	string? Reference = null,
	Dictionary<string, string>? Metadata = null,
	string? SuccessUrl = null,
	string? CancelUrl = null
)
{
	/// <summary>Null when the request asks for no collection and carries no labels.</summary>
	public PaymentCollection? ToCollection() =>
		DueDate is null
		&& string.IsNullOrWhiteSpace(PayerEmail)
		&& string.IsNullOrWhiteSpace(Reference)
		&& Metadata is not { Count: > 0 }
		&& string.IsNullOrWhiteSpace(SuccessUrl)
		&& string.IsNullOrWhiteSpace(CancelUrl)
			? null
			: new PaymentCollection(
				DueDate,
				PayerEmail,
				Reminders,
				Reference: Reference,
				Metadata: Metadata,
				SuccessUrl: SuccessUrl,
				CancelUrl: CancelUrl
			);
}
