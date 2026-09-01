namespace StoCash.Email.Parsing.Semantic;

/// <summary>
/// Which of the several dates a notification carries belongs to the movement.
/// A bank mail routinely holds an execution date, a value date, a statement
/// period and a deadline; only the first two say when the money moved.
/// </summary>
internal static class DateRolePrototypes
{
	public static IReadOnlyList<(DateRole Label, string Phrase)> All { get; } = Build();

	private const string Transaction =
		@"data operazione
		data valuta
		data contabile
		data esecuzione
		data accredito
		data del bonifico
		eseguito il
		effettuato il
		accreditato il
		ricevuto il
		in data
		data e ora dell operazione
		transaction date
		value date
		booking date
		executed on
		processed on
		received on
		posted on
		data";

	private const string Other =
		@"data di scadenza
		entro il
		scadenza
		valido fino al
		periodo di riferimento
		data di nascita
		aggiornato al
		prossimo addebito
		disponibile fino al
		due date
		expires on
		valid until
		period from
		next payment on
		as of";

	private static (DateRole, string)[] Build()
	{
		var prototypes = new List<(DateRole, string)>(64);

		PrototypeCorpus.Add(prototypes, DateRole.Transaction, Transaction);
		PrototypeCorpus.Add(prototypes, DateRole.Other, Other);

		return [.. prototypes];
	}
}
