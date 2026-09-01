namespace StoCash.Email.Tests;

/// <summary>
/// The point of the whole exercise: five banks describing one event five ways,
/// and no per-bank pattern for any of them.
/// </summary>
public class SemanticEmailParserPhrasingTests
{
	public static TheoryData<string> Wordings =>
		[
			"Hai ricevuto un bonifico di 25,00 EUR da Mario Rossi.",
			"Accredito ricevuto: EUR 25,00.",
			"Il bonifico di 25,00 EUR disposto da Mario Rossi e' stato accreditato.",
			"Ti e' stato accreditato l'importo di 25 EUR.",
			"Bonifico in entrata: 25,00 EUR.",
			"Ti abbiamo accreditato 25,00 EUR sul tuo conto corrente.",
			"Nuovo accredito sul tuo conto: 25,00 EUR.",
		];

	[Theory]
	[MemberData(nameof(Wordings))]
	public void Parse_ReadsEveryWordingAsTheSameIncomingTransfer(string body)
	{
		var notification = SemanticParserFixture.Parse(body);

		Assert.NotNull(notification);
		Assert.Equal(TransactionKind.Credit, notification.Kind);
		Assert.Equal(25.00m, notification.Amount);
		Assert.Equal("EUR", notification.Currency);
	}

	/// <summary>
	/// The same wordings against the deterministic parser alone. It needs a
	/// literal "Importo:" / "Amount:" label, a token or an IBAN, and none of
	/// these sentences has one — which is exactly the gap the semantic pass
	/// exists to close, and why this assertion is worth pinning.
	/// </summary>
	[Theory]
	[MemberData(nameof(Wordings))]
	public void DeterministicParserAlone_ExtractsNothingFromAnyOfThem(string body)
	{
		var parser = new DeterministicEmailParser();

		var notification = parser.Parse(
			new EmailMessage("service@bank.example", null, body, SemanticParserFixture.ReceivedAt)
		);

		Assert.Null(notification);
	}

	[Fact]
	public void Parse_ReadsTheEnglishWordingTheSameWay()
	{
		var notification = SemanticParserFixture.Parse(
			"You have received a payment of EUR 25.00 from Mario Rossi."
		);

		Assert.NotNull(notification);
		Assert.Equal(TransactionKind.Credit, notification.Kind);
		Assert.Equal(25.00m, notification.Amount);
		Assert.Equal("Mario Rossi", notification.Debtor);
	}

	[Fact]
	public void Parse_NamesTheCounterpartyFromEitherACueOrALabel()
	{
		var inline = SemanticParserFixture.Parse(
			"Hai ricevuto un bonifico di 25,00 EUR da Mario Rossi."
		);
		var labelled = SemanticParserFixture.Parse(
			"Bonifico in entrata\nOrdinante: Mario Rossi\nImporto: 25,00 EUR"
		);

		Assert.Equal("Mario Rossi", inline!.Debtor);
		Assert.Equal("Mario Rossi", labelled!.Debtor);
	}

	[Fact]
	public void Parse_LeavesTheCounterpartyNullWhenTheNotificationNamesNobody()
	{
		var notification = SemanticParserFixture.Parse("Accredito ricevuto: EUR 25,00.");

		Assert.NotNull(notification);
		Assert.Null(notification.Debtor);
		Assert.Equal(25.00m, notification.Amount);
	}
}
