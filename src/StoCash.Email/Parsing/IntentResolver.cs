using StoCash.Application.Configuration;
using StoCash.Application.Messaging;
using StoCash.Email.Parsing.Semantic;
using StoCash.Email.Parsing.Text;

namespace StoCash.Email.Parsing;

/// <summary>
/// What kind of event the message announces, decided sentence by sentence.
///
/// The message is judged by its most informative sentence, not by its average:
/// a notification is one line that matters wrapped in greetings, disclaimers
/// and footers, and scoring the whole text at once lets the boilerplate
/// outvote the line that carries the meaning.
///
/// A balance or a marketing notice can only win when nothing else does. Those
/// two labels describe the *absence* of a movement, so "Pagamento di EUR 50
/// effettuato. Saldo disponibile EUR 1.250." is a debit that mentions a
/// balance, never a balance notice that mentions a payment.
/// </summary>
internal static class IntentResolver
{
	public static Classification<TransactionKind> Resolve(
		PrototypeClassifier<TransactionKind> classifier,
		string text,
		SemanticParsingOptions settings
	)
	{
		var none = new Classification<TransactionKind>(TransactionKind.Unknown, 0, 0);
		var best = none;
		var bestMovement = none;

		foreach (var sentence in TextWindows.Sentences(text))
		{
			var verdict = classifier.Classify(sentence);
			if (verdict.Score > best.Score)
			{
				best = verdict;
			}

			if (IsMovement(verdict.Label) && verdict.Score > bestMovement.Score)
			{
				bestMovement = verdict;
			}
		}

		if (bestMovement.Score >= settings.MinimumKindScore)
		{
			return bestMovement;
		}

		return best.Score >= settings.MinimumKindScore ? best : none;
	}

	private static bool IsMovement(TransactionKind kind) =>
		kind
			is TransactionKind.Credit
				or TransactionKind.Debit
				or TransactionKind.Refund
				or TransactionKind.Fee
				or TransactionKind.Rejected;
}
