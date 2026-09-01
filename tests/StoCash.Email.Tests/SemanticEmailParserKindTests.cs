namespace StoCash.Email.Tests;

/// <summary>
/// Every one of these carries a well-formed amount that would match a pending
/// payment. Telling them apart is the difference between reconciling and
/// settling a payment because the bank wrote to say it had refused one.
/// </summary>
public class SemanticEmailParserKindTests
{
	[Theory]
	[InlineData("Hai ricevuto un bonifico di 40,00 EUR.", TransactionKind.Credit)]
	[InlineData("Hai effettuato un pagamento di 40,00 EUR.", TransactionKind.Debit)]
	[InlineData("Ti abbiamo accreditato un rimborso di 40,00 EUR.", TransactionKind.Refund)]
	[InlineData("Addebito commissioni: 40,00 EUR", TransactionKind.Fee)]
	[InlineData("Il bonifico di 40,00 EUR e' stato respinto.", TransactionKind.Rejected)]
	[InlineData("Il tuo saldo disponibile e' di 40,00 EUR.", TransactionKind.BalanceUpdate)]
	public void Parse_TellsTheKindsApart(string body, TransactionKind expected)
	{
		var notification = SemanticParserFixture.Parse(body);

		Assert.NotNull(notification);
		Assert.Equal(expected, notification.Kind);
	}

	[Fact]
	public void Parse_RecognisesMarketingMailAsNotATransaction()
	{
		var notification = SemanticParserFixture.Parse(
			"Scopri le nuove offerte riservate a te. Sconto fino a 30 EUR sul primo acquisto."
		);

		Assert.NotNull(notification);
		Assert.Equal(TransactionKind.NotATransaction, notification.Kind);
	}

	[Fact]
	public void Parse_ReturnsNullWhenThereIsNothingToUnderstand()
	{
		Assert.Null(SemanticParserFixture.Parse("Ciao, ci vediamo domani in ufficio."));
	}

	/// <summary>
	/// A rejection still reports its amount — reconciliation needs it to know
	/// which payment the message is about before deciding not to settle it.
	/// </summary>
	[Fact]
	public void Parse_StillReportsTheAmountOfARejectedTransfer()
	{
		var notification = SemanticParserFixture.Parse(
			"Il bonifico di 40,00 EUR e' stato respinto per saldo insufficiente."
		);

		Assert.NotNull(notification);
		Assert.Equal(40.00m, notification.Amount);
		Assert.Equal(TransactionKind.Rejected, notification.Kind);
		Assert.True(notification.Confidence.Kind > 0.45);
	}

	[Fact]
	public void Parse_ReportsLowConfidenceWhenNothingQualifiesTheAmount()
	{
		var qualified = SemanticParserFixture.Parse("Accredito ricevuto: EUR 25,00.");
		var bare = SemanticParserFixture.Parse("Riepilogo\n25,00 EUR\nGrazie.");

		Assert.NotNull(qualified);
		Assert.NotNull(bare);
		Assert.True(bare.Confidence.Overall < qualified.Confidence.Overall);
	}
}
