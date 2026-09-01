namespace StoCash.Email.Parsing.Semantic;

/// <summary>
/// The words that qualify a number, per role. Unlike the intent corpus these
/// are fragments rather than sentences, because what decides a number's role
/// is the phrase immediately in front of it — "commissione di", "saldo
/// disponibile", "hai ricevuto un bonifico di" — not the paragraph it sits in.
///
/// This is the corpus that keeps a balance or a fee from being read as the
/// transaction, which is the single most expensive mistake this parser can
/// make: every other error costs a manual confirmation, that one settles the
/// wrong payment.
/// </summary>
internal static class AmountRolePrototypes
{
	public static IReadOnlyList<(AmountRole Label, string Phrase)> All { get; } = Build();

	private const string Transaction =
		@"importo
		importo di
		l importo di
		per un importo di
		importo dell operazione
		importo operazione
		importo bonifico
		importo accreditato
		importo pagato
		un bonifico di
		bonifico di
		bonifico in entrata
		bonifico in ingresso
		accredito di
		accredito ricevuto
		accredito sul tuo conto
		accreditato sul tuo conto
		accreditato l importo di
		ti e stato accreditato
		hai ricevuto
		hai ricevuto un bonifico di
		hai ricevuto un pagamento di
		pagamento di
		pagamento ricevuto
		hai pagato
		addebito di
		somma di
		versamento di
		incasso di
		totale operazione
		valore dell operazione
		amount
		amount of
		for the amount of
		transaction amount
		payment of
		a payment of
		you received
		you have received
		transfer of
		credited with
		has been credited
		total amount";

	private const string Balance =
		@"saldo
		saldo disponibile
		saldo contabile
		nuovo saldo
		saldo aggiornato
		saldo del conto
		il tuo saldo e di
		saldo attuale
		disponibilita
		disponibilita residua
		saldo disponibile sul conto
		giacenza
		residuo
		fido residuo
		balance
		available balance
		current balance
		new balance
		account balance
		remaining balance
		your balance is";

	private const string Fee =
		@"commissione
		commissione di
		commissioni
		commissioni applicate
		spese
		spese di
		spese di incasso
		costo dell operazione
		costi
		canone
		canone mensile
		imposta di bollo
		oneri
		competenze
		fee
		fees
		transaction fee
		service fee
		charge of
		charges
		cost of";

	private const string Other =
		@"limite
		massimale
		plafond disponibile
		limite di spesa
		iva
		imponibile
		tasso
		interessi maturati
		rata
		premio
		punti
		credit limit
		spending limit
		vat
		interest
		instalment
		reward points
		sconto fino a
		sconto di
		discount of";

	private static (AmountRole, string)[] Build()
	{
		var prototypes = new List<(AmountRole, string)>(128);

		PrototypeCorpus.Add(prototypes, AmountRole.Transaction, Transaction);
		PrototypeCorpus.Add(prototypes, AmountRole.Balance, Balance);
		PrototypeCorpus.Add(prototypes, AmountRole.Fee, Fee);
		PrototypeCorpus.Add(prototypes, AmountRole.Other, Other);

		return [.. prototypes];
	}
}
