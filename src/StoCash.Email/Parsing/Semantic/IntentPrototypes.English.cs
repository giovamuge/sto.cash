using StoCash.Application.Messaging;

namespace StoCash.Email.Parsing.Semantic;

/// <summary>
/// The same corpus in English. Kept in its own file so each language stays
/// readable and can be extended by someone who speaks it, without either half
/// pushing the other past the point where it can be reviewed at a glance.
/// </summary>
internal static partial class IntentPrototypes
{
	private const string EnglishCredit =
		@"you have received a payment
		you received a transfer
		incoming transfer credited to your account
		has been credited to your account
		payment received
		funds received on your account
		money in
		an amount was credited";

	private const string EnglishDebit =
		@"payment sent
		you sent a payment
		you have paid
		debited from your account
		outgoing transfer executed
		card purchase authorised
		cash withdrawal
		direct debit collected";

	private const string EnglishRefund =
		@"refund issued
		you received a refund
		the amount has been refunded
		transaction reversed
		chargeback processed";

	private const string EnglishFee =
		@"service fee charged
		monthly account fee
		transaction fee applied
		charge for the service
		stamp duty charged";

	private const string EnglishRejected =
		@"payment declined
		transaction failed
		your payment was rejected
		we could not process your payment
		transfer could not be completed
		insufficient funds";

	private const string EnglishBalance =
		@"your account balance
		available balance is
		your statement is available
		monthly account summary
		current balance of the account";

	private const string EnglishNoise =
		@"verification code
		confirm your email address
		terms and conditions update
		special offer for you
		password reset request";

	private static void AddEnglish(List<(TransactionKind, string)> prototypes)
	{
		PrototypeCorpus.Add(prototypes, TransactionKind.Credit, EnglishCredit);
		PrototypeCorpus.Add(prototypes, TransactionKind.Debit, EnglishDebit);
		PrototypeCorpus.Add(prototypes, TransactionKind.Refund, EnglishRefund);
		PrototypeCorpus.Add(prototypes, TransactionKind.Fee, EnglishFee);
		PrototypeCorpus.Add(prototypes, TransactionKind.Rejected, EnglishRejected);
		PrototypeCorpus.Add(prototypes, TransactionKind.BalanceUpdate, EnglishBalance);
		PrototypeCorpus.Add(prototypes, TransactionKind.NotATransaction, EnglishNoise);
	}
}
