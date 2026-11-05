namespace StoCash.Email.Tests;

public class DeterministicEmailParserTemplateTests
{
	private static readonly DateTimeOffset ReceivedAt = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
	private readonly DeterministicEmailParser _parser = new();

	[Fact]
	public void Parse_UsesTemplateDerivedLabel_MatchingWhicheverVariantTheMessageIs()
	{
		var source = NotificationSource.Create(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"Fineco",
			"@finecobank.com",
			FilterFormat.Manual,
			ReceivedAt
		);
		var instant = ExtractionTemplate.Create(
			source.Id,
			"Bonifico istantaneo",
			"Importo: {{amount}}",
			ReceivedAt
		);
		var sepa = ExtractionTemplate.Create(
			source.Id,
			"Bonifico SEPA",
			"Totale: {{amount}}",
			ReceivedAt
		);

		var instantMessage = new EmailMessage(
			"service@finecobank.com",
			"Bonifico istantaneo",
			"Importo: 42.50 EUR",
			ReceivedAt
		);
		var sepaMessage = new EmailMessage(
			"service@finecobank.com",
			"Bonifico SEPA",
			"Totale: 15.00 EUR",
			ReceivedAt
		);

		var instantNotification = _parser.Parse(
			instantMessage,
			NotificationSourceMatch.Of(source, [instant, sepa])
		);
		var sepaNotification = _parser.Parse(
			sepaMessage,
			NotificationSourceMatch.Of(source, [instant, sepa])
		);

		Assert.NotNull(instantNotification);
		Assert.Equal(42.50m, instantNotification.Amount);
		Assert.NotNull(sepaNotification);
		Assert.Equal(15.00m, sepaNotification.Amount);
	}

	[Fact]
	public void Parse_FallsBackToSourceAmountLabel_WhenNoTemplateLabelMatches()
	{
		var source = NotificationSource.Create(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"N26",
			"@n26.com",
			FilterFormat.Manual,
			ReceivedAt,
			amountLabel: "Importo"
		);
		var template = ExtractionTemplate.Create(
			source.Id,
			"Bonifico SEPA",
			"Totale: {{amount}}",
			ReceivedAt
		);

		var message = new EmailMessage(
			"notifications@n26.com",
			"Bonifico ricevuto",
			"Importo: 5.00 EUR",
			ReceivedAt
		);

		var notification = _parser.Parse(message, NotificationSourceMatch.Of(source, [template]));

		Assert.NotNull(notification);
		Assert.Equal(5.00m, notification.Amount);
	}

	[Fact]
	public void Parse_PoolsLabelsAcrossTemplates_AmountFromOneTemplateIbanFromAnother()
	{
		var source = NotificationSource.Create(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"Fineco",
			"@finecobank.com",
			FilterFormat.Manual,
			ReceivedAt
		);
		var amountTemplate = ExtractionTemplate.Create(
			source.Id,
			"Amount only",
			"Importo: {{amount}}",
			ReceivedAt
		);
		var ibanTemplate = ExtractionTemplate.Create(
			source.Id,
			"Iban only",
			"IBAN mittente: {{iban}}",
			ReceivedAt
		);

		var message = new EmailMessage(
			"service@finecobank.com",
			"Bonifico",
			"Importo: 42.50 EUR\nIBAN mittente: IT60X0542811101000000123456",
			ReceivedAt
		);

		var notification = _parser.Parse(
			message,
			NotificationSourceMatch.Of(source, [amountTemplate, ibanTemplate])
		);

		Assert.NotNull(notification);
		Assert.Equal(42.50m, notification.Amount);
		Assert.Equal("IT60X0542811101000000123456", notification.Iban);
	}
}
