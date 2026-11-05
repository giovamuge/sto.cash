namespace StoCash.Email.Tests;

public class DeterministicEmailParserSourceLabelTests
{
	private static readonly DateTimeOffset ReceivedAt = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
	private readonly DeterministicEmailParser _parser = new();

	[Fact]
	public void Parse_UsesSourceAmountLabel_WhenSet()
	{
		var source = NotificationSource.Create(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"N26",
			"@n26.com",
			FilterFormat.Manual,
			ReceivedAt,
			amountLabel: "Totale accreditato"
		);
		var message = new EmailMessage(
			"notifications@n26.com",
			"Bonifico ricevuto",
			"Totale accreditato: 12.34 EUR",
			ReceivedAt
		);

		var notification = _parser.Parse(message, NotificationSourceMatch.Of(source));

		Assert.NotNull(notification);
		Assert.Null(notification.Token);
		Assert.Equal(12.34m, notification.Amount);
		Assert.Equal("EUR", notification.Currency);
		Assert.Equal("N26", notification.Provider);
	}

	[Fact]
	public void Parse_FallsBackToGenericAmount_WhenSourceLabelDoesNotMatch()
	{
		var source = NotificationSource.Create(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"Fineco",
			"@finecobank.com",
			FilterFormat.Manual,
			ReceivedAt,
			amountLabel: "Totale accreditato"
		);
		var message = new EmailMessage(
			"service@finecobank.com",
			"Fineco: bonifico istantaneo in ingresso",
			"Importo: 1.50 EUR",
			ReceivedAt
		);

		var notification = _parser.Parse(message, NotificationSourceMatch.Of(source));

		Assert.NotNull(notification);
		Assert.Equal(1.50m, notification.Amount);
		Assert.Equal("EUR", notification.Currency);
	}

	[Fact]
	public void Parse_UsesSourceIbanLabel_WhenSet()
	{
		var source = NotificationSource.Create(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"N26",
			"@n26.com",
			FilterFormat.Manual,
			ReceivedAt,
			ibanLabel: "IBAN mittente"
		);
		var message = new EmailMessage(
			"notifications@n26.com",
			"Bonifico ricevuto",
			"IBAN mittente: IT60 X054 2811 1010 0000 0123 456\n"
				+ "IBAN destinatario: IT00 Y000 0000 0000 0000 0000 000",
			ReceivedAt
		);

		var notification = _parser.Parse(message, NotificationSourceMatch.Of(source));

		Assert.NotNull(notification);
		Assert.Equal("IT60X0542811101000000123456", notification.Iban);
	}

	[Fact]
	public void Parse_FallsBackToGenericDebtor_WhenNoSourceLabelSet()
	{
		var message = new EmailMessage(
			"service@finecobank.com",
			"Fineco: bonifico istantaneo in ingresso",
			"Ordinante: Mario Rossi\nImporto: 1.50 EUR",
			ReceivedAt
		);

		var notification = _parser.Parse(message);

		Assert.NotNull(notification);
		Assert.Equal("Mario Rossi", notification.Debtor);
	}

	[Fact]
	public void Parse_UsesSourceDebtorLabel_WhenSet()
	{
		var source = NotificationSource.Create(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"N26",
			"@n26.com",
			FilterFormat.Manual,
			ReceivedAt,
			debtorLabel: "Mittente pagamento"
		);
		var message = new EmailMessage(
			"notifications@n26.com",
			"Bonifico ricevuto",
			"Mittente pagamento: Jane Doe\nImporto: 1.50 EUR",
			ReceivedAt
		);

		var notification = _parser.Parse(message, NotificationSourceMatch.Of(source));

		Assert.NotNull(notification);
		Assert.Equal("Jane Doe", notification.Debtor);
	}
}
