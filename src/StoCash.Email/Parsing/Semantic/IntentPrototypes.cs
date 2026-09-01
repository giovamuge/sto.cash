using StoCash.Application.Messaging;

namespace StoCash.Email.Parsing.Semantic;

/// <summary>
/// Real phrasings of each kind of event a bank announces, in Italian. These
/// are the training data: adding a wording a bank actually uses is a one-line
/// change here, and it improves every source at once instead of adding another
/// per-bank pattern.
///
/// The phrases deliberately overlap and repeat words. Nearest-prototype
/// matching wants coverage of how things are said, not a minimal set of
/// keywords — "il bonifico disposto da e stato accreditato" earns its place
/// precisely because "disposto" would otherwise pull it towards a debit.
/// </summary>
internal static partial class IntentPrototypes
{
	public static IReadOnlyList<(TransactionKind Label, string Phrase)> All { get; } = Build();

	private const string ItalianCredit =
		@"hai ricevuto un bonifico
		hai ricevuto un pagamento
		accredito ricevuto
		nuovo accredito sul tuo conto
		abbiamo provveduto ad accreditare sul conto corrente
		ti e stato accreditato l importo
		e stato accreditato sul tuo conto
		il bonifico disposto da e stato accreditato
		bonifico in entrata
		bonifico in ingresso
		bonifico istantaneo in ingresso
		accredito bonifico sepa
		pagamento ricevuto sul tuo conto
		hai incassato un pagamento
		versamento ricevuto
		bonifico a tuo favore
		ti abbiamo accreditato sul tuo conto corrente";

	private const string ItalianDebit =
		@"pagamento effettuato
		hai effettuato un pagamento
		addebito sul tuo conto
		e stato addebitato sul conto
		bonifico disposto correttamente
		hai disposto un bonifico
		bonifico inviato
		pagamento inviato
		hai pagato
		acquisto effettuato con la carta
		prelievo effettuato
		addebito diretto sepa
		bonifico in uscita";

	private const string ItalianRefund =
		@"hai ricevuto un rimborso
		rimborso accreditato sul tuo conto
		e stato emesso un rimborso
		storno dell operazione
		operazione stornata
		reso rimborsato
		ti abbiamo accreditato un rimborso";

	private const string ItalianFee =
		@"commissione applicata all operazione
		addebito commissioni
		spese di gestione addebitate
		canone mensile addebitato
		imposta di bollo addebitata
		competenze e spese del trimestre
		costo dell operazione addebitato
		commissione sul bonifico
		commissione di incasso addebitata";

	private const string ItalianRejected =
		@"operazione rifiutata
		pagamento rifiutato
		bonifico non eseguito
		il pagamento non e andato a buon fine
		transazione respinta
		operazione non autorizzata
		pagamento fallito
		saldo insufficiente per l operazione
		il pagamento e stato rifiutato
		il bonifico e stato respinto
		l operazione e stata rifiutata";

	private const string ItalianBalance =
		@"il tuo saldo disponibile
		saldo aggiornato del conto
		saldo contabile del conto corrente
		riepilogo del conto
		estratto conto disponibile
		situazione del conto aggiornata
		disponibilita sul conto";

	private const string ItalianNoise =
		@"codice di verifica
		conferma il tuo indirizzo email
		newsletter mensile
		scopri le nuove offerte
		aggiornamento delle condizioni contrattuali
		informativa privacy aggiornata
		promozione riservata a te
		sconto riservato ai clienti
		offerta speciale per te";

	private static (TransactionKind, string)[] Build()
	{
		var prototypes = new List<(TransactionKind, string)>(128);

		PrototypeCorpus.Add(prototypes, TransactionKind.Credit, ItalianCredit);
		PrototypeCorpus.Add(prototypes, TransactionKind.Debit, ItalianDebit);
		PrototypeCorpus.Add(prototypes, TransactionKind.Refund, ItalianRefund);
		PrototypeCorpus.Add(prototypes, TransactionKind.Fee, ItalianFee);
		PrototypeCorpus.Add(prototypes, TransactionKind.Rejected, ItalianRejected);
		PrototypeCorpus.Add(prototypes, TransactionKind.BalanceUpdate, ItalianBalance);
		PrototypeCorpus.Add(prototypes, TransactionKind.NotATransaction, ItalianNoise);

		AddEnglish(prototypes);

		return [.. prototypes];
	}
}
