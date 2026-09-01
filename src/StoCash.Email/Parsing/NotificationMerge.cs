using StoCash.Application.Messaging;
using StoCash.Domain.Notifications;

namespace StoCash.Email.Parsing;

/// <summary>
/// Reconciles the two readings of the same message: what the labels said and
/// what the words meant.
///
/// A configured or built-in label wins by default — it is an exact statement
/// by someone who knew this bank's format, and that beats inference. The one
/// case where it does not is when the interpretation recognised that labelled
/// number as a fee or a balance and found a different amount playing the role
/// of the transaction. That is the failure a label cannot detect on its own:
/// "Importo commissioni" matches an "Importo" label perfectly.
/// </summary>
internal static class NotificationMerge
{
	public static PaymentNotification? Combine(
		PaymentNotification? extracted,
		TransactionInterpretation interpretation,
		NotificationSource? source,
		DateTimeOffset receivedAt
	)
	{
		var token = extracted?.Token ?? interpretation.Token;
		var (amount, currency, amountConfidence) = ResolveAmount(extracted, interpretation);

		var carriesValue =
			token is not null
			|| amount is not null
			|| extracted?.Iban is not null
			|| interpretation.Fee is not null
			|| interpretation.Balance is not null;

		if (!carriesValue && !IsFinding(interpretation))
		{
			return null;
		}

		var confidence = token is not null
			? NotificationConfidence.Certain with
			{
				Kind = interpretation.Confidence.Kind,
			}
			: ConfidenceScale.Combine(
				interpretation.Confidence.Kind,
				amountConfidence,
				interpretation.Confidence.Counterparty,
				interpretation.Confidence.Reference
			);

		return new PaymentNotification(
			extracted?.Provider ?? source?.DisplayName,
			token,
			amount,
			currency,
			extracted?.Iban,
			extracted?.Debtor ?? interpretation.Sender,
			receivedAt
		)
		{
			Kind = interpretation.Kind,
			Beneficiary = interpretation.Recipient,
			Reference = interpretation.Reference,
			TransactionId = interpretation.TransactionId,
			TransactionDate = interpretation.TransactionDate,
			Fee = interpretation.Fee,
			Balance = interpretation.Balance,
			Confidence = confidence,
		};
	}

	/// <summary>
	/// Whether a message with nothing to match is still worth reporting. For a
	/// balance notice, a rejection or a marketing mail, "there is nothing here
	/// to reconcile" is the answer rather than a parse failure, and saying so
	/// is what keeps the ingestion log honest about the difference. For a
	/// credit or a debit it is not: without an amount there is nothing to act
	/// on and nothing was really understood.
	/// </summary>
	private static bool IsFinding(TransactionInterpretation interpretation) =>
		interpretation.Kind
			is TransactionKind.BalanceUpdate
				or TransactionKind.NotATransaction
				or TransactionKind.Rejected;

	private static (decimal? Amount, string? Currency, double Confidence) ResolveAmount(
		PaymentNotification? extracted,
		TransactionInterpretation interpretation
	)
	{
		if (extracted?.Amount is { } labelled && !IsContextual(labelled, interpretation))
		{
			var agreed = interpretation.Amount == labelled;
			return (labelled, extracted.Currency, agreed ? 1 : ConfidenceScale.Deterministic);
		}

		if (interpretation.Amount is { } inferred)
		{
			return (inferred, interpretation.Currency, interpretation.Confidence.Amount);
		}

		return (null, null, 0);
	}

	/// <summary>
	/// True when the labelled number is one the interpretation identified as a
	/// fee or a balance while naming a different one as the transaction.
	/// </summary>
	private static bool IsContextual(decimal amount, TransactionInterpretation interpretation) =>
		interpretation.Amount is { } transaction
		&& transaction != amount
		&& (amount == interpretation.Fee || amount == interpretation.Balance);
}
