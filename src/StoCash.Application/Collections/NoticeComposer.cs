using System.Globalization;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Application.Messaging;
using StoCash.Domain.Identity;
using StoCash.Domain.Payments;

namespace StoCash.Application.Collections;

/// <summary>
/// The words of every collection email. Plain text on purpose: it renders the
/// same in every client, it survives forwarding, and a payment request that
/// looks like a marketing mail is one a payer learns to ignore.
///
/// Every payer-facing email names the owner and says what for, and carries the
/// link — never an IBAN in the body, which a forged copy could swap.
/// </summary>
public sealed class NoticeComposer(IOptions<AuthOptions> options)
{
	private static readonly CultureInfo Italian = CultureInfo.GetCultureInfo("it-IT");

	/// <returns>Null when the notice has nobody to go to.</returns>
	public OutgoingEmailMessage? Compose(NoticeKind kind, Payment payment, User owner)
	{
		var link = $"{options.Value.PublicBaseUrl.TrimEnd('/')}/pay/{payment.Token}";
		var who = owner.DisplayName ?? owner.Email;
		var amount = FormatAmount(payment);
		var what = payment.Description is { } description ? $" per «{description}»" : "";
		var due = payment.DueDate?.ToString("d MMMM yyyy", Italian);

		return kind switch
		{
			NoticeKind.Request => ToPayer(
				payment,
				$"{who} ti chiede {amount}{what}",
				$"{who} ti chiede {amount}{what}"
					+ (due is null ? "." : $", entro il {due}.")
					+ $"\n\nPuoi pagare da qui, con bonifico, PayPal, Revolut o Satispay:\n\n{link}"
			),
			NoticeKind.Reminder => ToPayer(
				payment,
				$"Promemoria: {amount} per {who}",
				$"Un promemoria: il pagamento di {amount}{what} a {who} scade il {due}."
					+ $"\n\n{link}\n\nSe hai già pagato, ignora questo messaggio: ce ne accorgiamo da soli."
			),
			NoticeKind.Overdue => ToPayer(
				payment,
				$"Pagamento scaduto: {amount} per {who}",
				$"Il pagamento di {amount}{what} a {who} era previsto per il {due} e non risulta ancora arrivato."
					+ $"\n\n{link}\n\nSe hai già pagato, ignora questo messaggio: a volte il bonifico impiega qualche giorno."
			),
			NoticeKind.Receipt => ToPayer(
				payment,
				$"Pagamento ricevuto: {amount}",
				$"{who} ha ricevuto il tuo pagamento di {amount}{what}. Grazie!"
			),
			NoticeKind.OwnerPaid => new OutgoingEmailMessage(
				owner.Email,
				$"Hai ricevuto {amount}{what}",
				$"È arrivato il pagamento di {amount}{what}"
					+ (payment.PayerName is { } payer ? $" da {payer}" : "")
					+ ".\n\nLo abbiamo riconosciuto e segnato come incassato."
			),
			NoticeKind.OwnerOverdue => new OutgoingEmailMessage(
				owner.Email,
				$"Non ancora pagato: {amount}{what}",
				$"Il pagamento di {amount}{what}"
					+ (payment.PayerName is { } late ? $" da {late}" : "")
					+ $", scaduto il {due}, non è arrivato nonostante i solleciti."
					+ "\n\nNon invieremo altri promemoria. Puoi contattare chi deve pagare, o segnarlo come pagato se lo ha fatto in altro modo."
			),
			_ => null,
		};
	}

	/// <summary>
	/// The payment's own currency, in Italian number format: "24,50 €",
	/// "24,50 USD". A culture's currency format would print euros for every
	/// payment, whatever it was asked in.
	/// </summary>
	private static string FormatAmount(Payment payment)
	{
		var number = payment.Amount.ToString("N2", Italian);
		return payment.Currency == "EUR" ? $"{number} €" : $"{number} {payment.Currency}";
	}

	private static OutgoingEmailMessage? ToPayer(Payment payment, string subject, string body) =>
		payment.PayerEmail is { } email ? new OutgoingEmailMessage(email, subject, body) : null;
}
