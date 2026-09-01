using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Email.Parsing.Semantic;
using StoCash.Email.Parsing.Text;

namespace StoCash.Email.Parsing;

/// <summary>
/// Reads one notification and reports what it means: the kind of event, which
/// number is the movement and which are context, who the counterparty is, and
/// how much of that can be trusted.
///
/// The split of labour is deliberate. Everything with a shape — amounts,
/// dates, IBANs, identifiers — is found deterministically, because a regex is
/// exact and a model is not. What has no shape — which of four amounts is the
/// transaction, whether "disposto" means money left or arrived — is decided by
/// similarity to real phrasings, because no pattern generalizes across the
/// wordings banks actually use.
///
/// The three classifiers are trained once from the corpora and are immutable
/// afterwards, so this type is safe to hold as a singleton and costs nothing
/// per message beyond the vectors it builds for that message.
/// </summary>
public sealed class TransactionInterpreter(IOptions<SemanticParsingOptions> options)
{
	private readonly PrototypeClassifier<Application.Messaging.TransactionKind> _intent =
		PrototypeClassifier<Application.Messaging.TransactionKind>.Train(IntentPrototypes.All);

	private readonly PrototypeClassifier<AmountRole> _amountRoles =
		PrototypeClassifier<AmountRole>.Train(AmountRolePrototypes.All);

	private readonly PrototypeClassifier<DateRole> _dateRoles = PrototypeClassifier<DateRole>.Train(
		DateRolePrototypes.All
	);

	public TransactionInterpretation Interpret(string text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return TransactionInterpretation.Empty;
		}

		var settings = options.Value;

		var amounts = AmountRoleResolver.Resolve(
			_amountRoles,
			text,
			AmountScanner.Scan(text),
			settings
		);
		var intent = IntentResolver.Resolve(_intent, text, settings);
		var date = DateRoleResolver.Resolve(_dateRoles, text, DateScanner.Scan(text), settings);
		var parties = PartyScanner.Scan(text);
		var causale = ReferenceScanner.FindCausale(text);

		var counterparty =
			parties.Sender is null && parties.Recipient is null ? 0
			: parties.Labelled ? ConfidenceScale.LabelledCue
			: ConfidenceScale.InlineCue;

		var confidence = ConfidenceScale.Combine(
			intent.Confidence(settings.FullCreditMargin),
			amounts.Confidence,
			counterparty,
			causale is null ? 0 : ConfidenceScale.ExplicitField
		);

		return new TransactionInterpretation(
			intent.Label,
			amounts.Amount,
			amounts.Currency,
			amounts.Fee,
			amounts.Balance,
			parties.Sender,
			parties.Recipient,
			causale,
			ReferenceScanner.FindTransactionId(text),
			ReferenceScanner.FindTokenIn(causale),
			date,
			confidence
		);
	}
}
