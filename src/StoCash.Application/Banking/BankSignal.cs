using StoCash.Application.Messaging;
using StoCash.Domain.Banking;
using StoCash.Domain.Payments;

namespace StoCash.Application.Banking;

/// <summary>A booked credit as the signal reconciliation reads — the same shape an email becomes.</summary>
internal static class BankSignal
{
	public static PaymentNotification From(BankCredit credit, BankConnection account)
	{
		// The booking day, at its start: earlier than the money's real arrival,
		// never later, so a payment due that day is judged in time.
		var booked = new DateTimeOffset(
			credit.BookingDate.ToDateTime(TimeOnly.MinValue),
			TimeSpan.Zero
		);

		return new PaymentNotification(
			$"Bank:{account.Institution}",
			PaymentTokenText.FindIn(credit.Reference),
			credit.Amount,
			credit.Currency,
			credit.DebtorIban,
			credit.Debtor,
			booked
		)
		{
			Kind = TransactionKind.Credit,
			Beneficiary = account.AccountName,
			Reference = credit.Reference,
			TransactionId = credit.TransactionId,
			TransactionDate = booked,
			Evidence = SettlementEvidence.Bank,
		};
	}
}
