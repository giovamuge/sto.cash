namespace StoCash.Email.Tests;

public class DeterministicEmailParserAmountTests
{
	private static readonly DateTimeOffset ReceivedAt = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
	private readonly DeterministicEmailParser _parser = new();

	[Fact]
	public void Parse_ExtractsTokenProviderAmountAndCurrency()
	{
		var message = new EmailMessage(
			"notifications@testbank.example",
			"Payment received",
			"Provider: TestBank\nAmount: 42.50 EUR\nToken: PAYX7K29Q4M",
			ReceivedAt
		);

		var notification = _parser.Parse(message);

		Assert.NotNull(notification);
		Assert.Equal("PAYX7K29Q4M", notification.Token);
		Assert.Equal("TestBank", notification.Provider);
		Assert.Equal(42.50m, notification.Amount);
		Assert.Equal("EUR", notification.Currency);
		Assert.Equal(ReceivedAt, notification.ReceivedAt);
	}

	[Fact]
	public void Parse_ReturnsNotificationWithoutAmount_WhenAmountLineMissing()
	{
		var message = new EmailMessage(
			"notifications@testbank.example",
			"Payment received",
			"Token: PAYX7K29Q4M",
			ReceivedAt
		);

		var notification = _parser.Parse(message);

		Assert.NotNull(notification);
		Assert.Null(notification.Amount);
		Assert.Null(notification.Currency);
	}

	[Fact]
	public void Parse_WithAmountButNoTokenAnywhere_ReturnsNotificationWithNullToken()
	{
		var message = new EmailMessage(
			"notifications@testbank.example",
			"Payment received",
			"Provider: TestBank\nAmount: 42.50 EUR",
			ReceivedAt
		);

		var notification = _parser.Parse(message);

		Assert.NotNull(notification);
		Assert.Null(notification.Token);
		Assert.Equal("TestBank", notification.Provider);
		Assert.Equal(42.50m, notification.Amount);
		Assert.Equal("EUR", notification.Currency);
	}

	[Fact]
	public void Parse_ExtractsAmountFromRealFinecoNotification_WithNoCausaleOrToken()
	{
		var message = new EmailMessage(
			"service@finecobank.com",
			"Fineco: bonifico istantaneo in ingresso",
			"""
			Gentile Giovanni Mugelli,

			La informiamo che abbiamo provveduto ad accreditare
			sul conto corrente n. ***436 il seguente bonifico istantaneo in ingresso:

			**********************************************************
			Ordinante: Giovanni Mugelli
			Importo: 1.50 EUR
			**********************************************************

			Grazie per aver scelto Fineco.
			""",
			ReceivedAt
		);

		var notification = _parser.Parse(message);

		Assert.NotNull(notification);
		Assert.Null(notification.Token);
		Assert.Equal(1.50m, notification.Amount);
		Assert.Equal("EUR", notification.Currency);
	}

	[Fact]
	public void Parse_AcceptsCommaDecimalSeparator()
	{
		var message = new EmailMessage(
			"notifications@testbank.example",
			"Payment received",
			"Importo: 1,50 EUR",
			ReceivedAt
		);

		var notification = _parser.Parse(message);

		Assert.NotNull(notification);
		Assert.Equal(1.50m, notification.Amount);
	}

	[Fact]
	public void Parse_ReturnsNull_WhenNeitherTokenNorAmountPresent()
	{
		var message = new EmailMessage(
			"someone@example.com",
			"Hi",
			"No token or amount here.",
			ReceivedAt
		);

		var notification = _parser.Parse(message);

		Assert.Null(notification);
	}
}
