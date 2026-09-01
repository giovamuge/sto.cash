namespace StoCash.Benchmarks;

/// <summary>
/// The shapes a notification actually arrives in, so the numbers describe the
/// work the ingestion path really does rather than a one-line best case.
///
/// The realistic body is deliberately mostly boilerplate: that is what a bank
/// sends, and it is what the sentence-by-sentence classification has to read
/// past to find the one line that means something.
/// </summary>
internal static class SampleNotifications
{
	public static DateTimeOffset ReceivedAt { get; } = new(2026, 3, 12, 9, 30, 0, TimeSpan.Zero);

	/// <summary>One sentence, no labels — the case regexes cannot handle at all.</summary>
	public const string Short = "Hai ricevuto un bonifico di 42,50 EUR da Mario Rossi.";

	public const string Realistic = """
		Gentile Giovanni Mugelli,

		La informiamo che abbiamo provveduto ad accreditare sul conto corrente
		n. ***436 il seguente bonifico istantaneo in ingresso:

		**********************************************************
		Ordinante: Mario Rossi
		Importo: 42,50 EUR
		Data operazione: 12/03/2026
		Causale: PAYX7K29Q4M
		**********************************************************

		Saldo disponibile aggiornato: 2.480,00 EUR
		Commissione applicata: 0,00 EUR

		Il presente messaggio e' generato automaticamente da un indirizzo non
		abilitato alla ricezione, la preghiamo di non rispondere. Per ogni
		esigenza puo' contattare il servizio clienti ai recapiti indicati nel
		sito o accedere alla sua area riservata.

		Le ricordiamo che questa comunicazione ha valore informativo e non
		sostituisce la contabile dell'operazione, disponibile nella sezione
		documenti della sua area riservata.

		Grazie per aver scelto la nostra banca.
		""";

	public const string Html = """
		<html><body>
		<p>Gentile cliente,</p>
		<table>
		  <tr><td>Ordinante</td><td>Mario Rossi</td></tr>
		  <tr><td>Importo</td><td>42,50 EUR</td></tr>
		  <tr><td>Saldo disponibile</td><td>2.480,00 EUR</td></tr>
		</table>
		<p>Hai ricevuto un bonifico sul tuo conto corrente.</p>
		<p style="font-size:10px">Messaggio generato automaticamente.</p>
		</body></html>
		""";

	/// <summary>The text layer of a contabile, where many banks put the causale.</summary>
	public const string AttachmentText = """
		CONTABILE DI BONIFICO
		Beneficiario: Giovanni Mugelli
		Ordinante: Mario Rossi
		IBAN ordinante: IT60X0542811101000000123456
		Importo: 42,50 EUR
		Data valuta: 12/03/2026
		Causale: PAYX7K29Q4M
		""";

	public static EmailMessage Message(string body, params string[] attachments) =>
		new("service@banca.example", "Bonifico in entrata", body, ReceivedAt, attachments);
}
