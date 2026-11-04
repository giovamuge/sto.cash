namespace StoCash.Email.Tests;

/// <summary>
/// Several amounts, one transaction. Every other error this parser can make
/// costs a manual confirmation; taking a balance or a fee for the transfer
/// settles the wrong payment, so this is the behaviour with the least room to
/// be approximately right.
/// </summary>
public class SemanticEmailParserAmountRoleTests
{
	[Fact]
	public void Parse_TakesThePaymentAndNotTheBalance()
	{
		var notification = SemanticParserFixture.Parse(
			"Pagamento di 50 EUR effettuato. Saldo disponibile 1.250,00 EUR."
		);

		Assert.NotNull(notification);
		Assert.Equal(50m, notification.Amount);
		Assert.Equal(1250.00m, notification.Balance);
		Assert.Equal(TransactionKind.Debit, notification.Kind);
	}

	[Fact]
	public void Parse_TakesTheTransferAndNotTheCommission()
	{
		var notification = SemanticParserFixture.Parse(
			"Commissione di 2 EUR sul bonifico di 50 EUR."
		);

		Assert.NotNull(notification);
		Assert.Equal(50m, notification.Amount);
		Assert.Equal(2m, notification.Fee);
	}

	[Fact]
	public void Parse_SeparatesTransferFeeAndBalanceInTheSameMessage()
	{
		var notification = SemanticParserFixture.Parse(
			"""
			Hai ricevuto un bonifico di 50,00 EUR da Mario Rossi.
			Commissione applicata: 1,50 EUR
			Saldo disponibile: 1.250,00 EUR
			"""
		);

		Assert.NotNull(notification);
		Assert.Equal(TransactionKind.Credit, notification.Kind);
		Assert.Equal(50.00m, notification.Amount);
		Assert.Equal(1.50m, notification.Fee);
		Assert.Equal(1250.00m, notification.Balance);
	}

	/// <summary>
	/// The one case where an explicit label loses. "Totale" is configured as
	/// this source's amount label and matches the balance line perfectly; only
	/// the words around each number can tell that the label landed on the
	/// wrong one.
	/// </summary>
	[Fact]
	public void Parse_OverridesAConfiguredLabelThatLandedOnTheBalance()
	{
		var source = NotificationSource.Create(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"Bank",
			"bank.example",
			FilterFormat.Manual,
			SemanticParserFixture.ReceivedAt,
			amountLabel: "Totale"
		);

		var parser = new SemanticEmailParser(
			new DeterministicEmailParser(),
			new TransactionInterpreter(TestOptions.SemanticParsing()),
			TestOptions.SemanticParsing()
		);

		var notification = parser.Parse(
			new EmailMessage(
				"service@bank.example",
				null,
				"Saldo Totale: 1.250,00 EUR\nHai ricevuto un bonifico di 50,00 EUR",
				SemanticParserFixture.ReceivedAt
			),
			NotificationSourceMatch.Of(source)
		);

		Assert.NotNull(notification);
		Assert.Equal(50.00m, notification.Amount);
		Assert.Equal(1250.00m, notification.Balance);
	}

	[Fact]
	public void Parse_KeepsAnExplicitLabelWhenNothingContradictsIt()
	{
		var notification = SemanticParserFixture.Parse(
			"Bonifico istantaneo in ingresso\nOrdinante: Mario Rossi\nImporto: 1.50 EUR"
		);

		Assert.NotNull(notification);
		Assert.Equal(1.50m, notification.Amount);
		Assert.Equal("EUR", notification.Currency);
		Assert.Equal("Mario Rossi", notification.Debtor);
		Assert.Equal(TransactionKind.Credit, notification.Kind);
	}

	[Fact]
	public void Parse_ReportsNoTransactionAmountForABalanceOnlyNotice()
	{
		var notification = SemanticParserFixture.Parse(
			"Il tuo saldo disponibile e' di 1.250,00 EUR."
		);

		Assert.NotNull(notification);
		Assert.Null(notification.Amount);
		Assert.Equal(1250.00m, notification.Balance);
		Assert.Equal(TransactionKind.BalanceUpdate, notification.Kind);
	}
}
