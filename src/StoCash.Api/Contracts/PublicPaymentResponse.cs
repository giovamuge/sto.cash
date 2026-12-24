using StoCash.Domain.Payments;
using StoCash.Domain.Payouts;

namespace StoCash.Api.Contracts;

/// <summary>
/// What someone holding a payment token is shown, and nothing more.
///
/// This is deliberately not <see cref="PaymentResponse"/>. That one is scoped
/// to the owner and carries fields a payer has no business seeing — the
/// expected payer IBAN, the callback URL and its delivery state. Here the
/// projection is built by hand so a field added to the payment cannot leak
/// into a public response by default.
///
/// The payee block is the exception that is *meant* to travel: an IBAN and a
/// holder name are what the payer needs in order to pay at all, and are what
/// the SEPA QR code is built from. Nothing identifies the owner beyond the
/// name on the account they asked to be paid into.
///
/// <see cref="ReturnUrl"/> travels too: the hosted checkout's way back to the
/// integrator's site, which the integrator chose for the payer to follow.
/// </summary>
public sealed record PublicPaymentResponse(
	string Token,
	decimal Amount,
	string Currency,
	PaymentStatus Status,
	DateTimeOffset ExpiresAt,
	string? Description,
	DateOnly? DueDate,
	PublicPayeeResponse? Payee,
	string? ReturnUrl
)
{
	public static PublicPaymentResponse FromDomain(Payment payment, PayoutAccount? payee) =>
		new(
			payment.Token,
			payment.Amount,
			payment.Currency,
			payment.Status,
			payment.ExpiresAt,
			payment.Description,
			payment.DueDate,
			payee is null ? null : PublicPayeeResponse.FromDomain(payee),
			payment.ReturnUrl
		);
}

/// <summary>
/// How to pay. Carries only what a payer needs to act — never the account's
/// id, its display name, or whether it is the owner's default, which are the
/// owner's own bookkeeping.
/// </summary>
public sealed record PublicPayeeResponse(
	string? Iban,
	string? HolderName,
	string? Bic,
	string? PayPalHandle,
	string? SatispayHandle,
	string? RevolutHandle
)
{
	public static PublicPayeeResponse FromDomain(PayoutAccount account) =>
		new(
			account.Iban,
			account.HolderName,
			account.Bic,
			account.PayPalHandle,
			account.SatispayHandle,
			account.RevolutHandle
		);
}
