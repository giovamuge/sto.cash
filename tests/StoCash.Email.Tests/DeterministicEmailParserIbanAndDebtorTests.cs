namespace StoCash.Email.Tests;

public class DeterministicEmailParserIbanAndDebtorTests
{
	private static readonly DateTimeOffset ReceivedAt = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
	private readonly DeterministicEmailParser _parser = new();

	[Fact]
	public void Parse_ExtractsIbanFromBody()
	{
		var message = new EmailMessage(
			"notifications@testbank.example",
			"Payment received",
			"Token: PAYX7K29Q4M\nIBAN: IT60X0542811101000000123456",
			ReceivedAt
		);

		var notification = _parser.Parse(message);

		Assert.NotNull(notification);
		Assert.Equal("IT60X0542811101000000123456", notification.Iban);
	}

	[Fact]
	public void Parse_ExtractsSpacedIbanFromAttachment_WhenBodyHasNoIban()
	{
		var message = new EmailMessage(
			"notifications@testbank.example",
			"Payment received",
			"Provider: TestBank\nAmount: 42.50 EUR",
			ReceivedAt,
			AttachmentTexts: ["IBAN: IT60 X054 2811 1010 0000 0123 456"]
		);

		var notification = _parser.Parse(message);

		Assert.NotNull(notification);
		Assert.Equal("IT60X0542811101000000123456", notification.Iban);
	}
}
