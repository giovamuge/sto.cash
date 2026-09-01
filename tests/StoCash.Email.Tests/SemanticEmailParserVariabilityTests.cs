namespace StoCash.Email.Tests;

/// <summary>
/// The shapes real notifications arrive in: HTML, either number convention,
/// currency on either side, several dates, and a page of text around the one
/// line that matters.
/// </summary>
public class SemanticEmailParserVariabilityTests
{
	[Theory]
	[InlineData("Hai ricevuto un bonifico di 1.250,00 EUR.")]
	[InlineData("Hai ricevuto un bonifico di 1,250.00 EUR.")]
	[InlineData("Hai ricevuto un bonifico di €1.250,00.")]
	[InlineData("Hai ricevuto un bonifico di 1.250,00€.")]
	[InlineData("Hai ricevuto un bonifico di EUR 1.250,00.")]
	public void Parse_ReadsEveryAmountFormatAsTheSameNumber(string body)
	{
		var notification = SemanticParserFixture.Parse(body);

		Assert.NotNull(notification);
		Assert.Equal(1250.00m, notification.Amount);
		Assert.Equal("EUR", notification.Currency);
	}

	[Fact]
	public void Parse_ReadsAnHtmlOnlyNotification()
	{
		var notification = SemanticParserFixture.Parse(
			"<html><body><p>Gentile cliente,</p>"
				+ "<table><tr><td>Importo</td><td>25,00 EUR</td></tr>"
				+ "<tr><td>Saldo disponibile</td><td>1.250,00 EUR</td></tr></table>"
				+ "<p>Hai ricevuto un bonifico da Mario Rossi.</p></body></html>"
		);

		Assert.NotNull(notification);
		Assert.Equal(25.00m, notification.Amount);
		Assert.Equal(1250.00m, notification.Balance);
		Assert.Equal(TransactionKind.Credit, notification.Kind);
	}

	[Fact]
	public void Parse_PicksTheOperationDateOutOfSeveral()
	{
		var notification = SemanticParserFixture.Parse(
			"""
			Estratto del 01/01/2026
			Hai ricevuto un bonifico di 25,00 EUR.
			Data operazione: 12/03/2026
			Valido fino al 31/12/2026
			"""
		);

		Assert.NotNull(notification);
		Assert.Equal(
			new DateTimeOffset(2026, 3, 12, 0, 0, 0, TimeSpan.Zero),
			notification.TransactionDate
		);
	}

	[Fact]
	public void Parse_LeavesTheTransactionDateNullWhenNoDateIsIntroducedAsOne()
	{
		var notification = SemanticParserFixture.Parse(
			"Hai ricevuto un bonifico di 25,00 EUR.\nValido fino al 31/12/2026"
		);

		Assert.NotNull(notification);
		Assert.Null(notification.TransactionDate);
	}

	[Fact]
	public void Parse_FindsTheSignalInsideABoilerplateHeavyNotification()
	{
		var notification = SemanticParserFixture.Parse(
			"""
			Gentile Giovanni Mugelli,

			La informiamo che abbiamo provveduto ad accreditare sul conto corrente
			n. ***436 il seguente bonifico istantaneo in ingresso:

			**********************************************************
			Ordinante: Mario Rossi
			Importo: 1.50 EUR
			**********************************************************

			Il presente messaggio e' generato automaticamente, non rispondere.
			Grazie per aver scelto la nostra banca.
			""",
			"Bonifico istantaneo in ingresso"
		);

		Assert.NotNull(notification);
		Assert.Equal(TransactionKind.Credit, notification.Kind);
		Assert.Equal(1.50m, notification.Amount);
		Assert.Equal("Mario Rossi", notification.Debtor);
	}

	[Fact]
	public void Parse_RecoversTheTokenAndTheCausaleFromTheReferenceField()
	{
		var notification = SemanticParserFixture.Parse(
			"Bonifico ricevuto\nImporto: 25,00 EUR\nCausale: PAY-X7K29Q4M"
		);

		Assert.NotNull(notification);
		Assert.Equal("PAYX7K29Q4M", notification.Token);
		Assert.Equal("PAY-X7K29Q4M", notification.Reference);
	}

	[Fact]
	public void Parse_ReadsTheProvidersOwnMovementIdentifier()
	{
		var notification = SemanticParserFixture.Parse(
			"Bonifico ricevuto\nImporto: 25,00 EUR\nTRN: AB12345678901234"
		);

		Assert.NotNull(notification);
		Assert.Equal("AB12345678901234", notification.TransactionId);
	}
}
