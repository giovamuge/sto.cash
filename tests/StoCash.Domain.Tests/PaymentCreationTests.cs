namespace StoCash.Domain.Tests;

public class PaymentCreationTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static Payment CreatePayment(
		decimal amount = 10m,
		string currency = "EUR",
		TimeSpan? expiration = null
	) => Payment.Create(amount, currency, "PAYX7K29Q4M", Now, expiration ?? TimeSpan.FromHours(1));

	[Fact]
	public void Create_StartsInPendingState()
	{
		var payment = CreatePayment();

		Assert.Equal(PaymentStatus.Pending, payment.Status);
		Assert.Null(payment.PaidAt);
		Assert.Equal(Now + TimeSpan.FromHours(1), payment.ExpiresAt);
	}

	[Fact]
	public void Create_UppercasesCurrency()
	{
		var payment = CreatePayment(currency: "eur");

		Assert.Equal("EUR", payment.Currency);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(-5)]
	public void Create_RejectsNonPositiveAmount(decimal amount)
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => CreatePayment(amount: amount));
	}

	[Fact]
	public void Create_RejectsEmptyCurrency()
	{
		Assert.Throws<ArgumentException>(() => CreatePayment(currency: ""));
	}

	[Fact]
	public void Create_WithNullIban_LeavesExpectedPayerIbanNull()
	{
		var payment = Payment.Create(10m, "EUR", "PAYX7K29Q4M", Now, TimeSpan.FromHours(1));

		Assert.Null(payment.ExpectedPayerIban);
	}

	[Fact]
	public void Create_WithSpacedIban_NormalizesToUppercaseSpaceFree()
	{
		var payment = Payment.Create(
			10m,
			"EUR",
			"PAYX7K29Q4M",
			Now,
			TimeSpan.FromHours(1),
			"it60 x054 2811 1010 0000 0123 456"
		);

		Assert.Equal("IT60X0542811101000000123456", payment.ExpectedPayerIban);
	}

	[Fact]
	public void Create_WithMalformedIban_Throws()
	{
		Assert.Throws<ArgumentException>(() =>
			Payment.Create(10m, "EUR", "PAYX7K29Q4M", Now, TimeSpan.FromHours(1), "not-an-iban")
		);
	}
}
