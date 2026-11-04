namespace StoCash.Email.Tests;

public class DeterministicEmailParserTokenTests
{
	private static readonly DateTimeOffset ReceivedAt = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
	private readonly DeterministicEmailParser _parser = new();

	[Fact]
	public void Parse_NormalizesDashInToken_WhenSourceTextIncludesOne()
	{
		var message = new EmailMessage(
			"notifications@testbank.example",
			"Payment received",
			"Token: PAY-X7K29Q4M",
			ReceivedAt
		);

		var notification = _parser.Parse(message);

		Assert.NotNull(notification);
		Assert.Equal("PAYX7K29Q4M", notification.Token);
	}

	[Fact]
	public void Parse_ReturnsNull_WhenNoTokenPresent()
	{
		var message = new EmailMessage("someone@example.com", "Hi", "No token here.", ReceivedAt);

		var notification = _parser.Parse(message);

		Assert.Null(notification);
	}

	[Fact]
	public void Parse_FindsTokenInSubject_WhenMissingFromBody()
	{
		var message = new EmailMessage(
			"notifications@testbank.example",
			"Reference PAYX7K29Q4M",
			"Thanks for using our service.",
			ReceivedAt
		);

		var notification = _parser.Parse(message);

		Assert.NotNull(notification);
		Assert.Equal("PAYX7K29Q4M", notification.Token);
		Assert.Null(notification.Amount);
		Assert.Null(notification.Currency);
	}

	[Fact]
	public void Parse_FallsBackToAttachmentText_WhenBodyAndSubjectHaveNoToken()
	{
		var message = new EmailMessage(
			"notifications@testbank.example",
			"You received a payment",
			"You received a payment. Log in to your account for details.",
			ReceivedAt,
			AttachmentTexts: ["Provider: TestBank\nAmount: 42.50 EUR\nToken: PAYX7K29Q4M"]
		);

		var notification = _parser.Parse(message);

		Assert.NotNull(notification);
		Assert.Equal("PAYX7K29Q4M", notification.Token);
		Assert.Equal("TestBank", notification.Provider);
		Assert.Equal(42.50m, notification.Amount);
		Assert.Equal("EUR", notification.Currency);
	}

	[Fact]
	public void Parse_PrefersBodyToken_OverAttachmentToken()
	{
		var message = new EmailMessage(
			"notifications@testbank.example",
			"Payment received",
			"Token: PAYX7K29Q4M",
			ReceivedAt,
			AttachmentTexts: ["Token: PAY00000000"]
		);

		var notification = _parser.Parse(message);

		Assert.NotNull(notification);
		Assert.Equal("PAYX7K29Q4M", notification.Token);
	}

	[Fact]
	public void Parse_UsesTemplateDerivedTokenLabel()
	{
		var source = NotificationSource.Create(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"N26",
			"@n26.com",
			FilterFormat.Manual,
			ReceivedAt
		);
		var template = ExtractionTemplate.Create(
			source.Id,
			"Bonifico",
			"Riferimento: {{token}}",
			ReceivedAt
		);

		var message = new EmailMessage(
			"notifications@n26.com",
			"Bonifico ricevuto",
			"Riferimento: PAYX7K29Q4M",
			ReceivedAt
		);

		var notification = _parser.Parse(message, NotificationSourceMatch.Of(source, [template]));

		Assert.NotNull(notification);
		Assert.Equal("PAYX7K29Q4M", notification.Token);
	}
}
