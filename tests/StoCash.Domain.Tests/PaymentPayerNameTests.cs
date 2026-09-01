namespace StoCash.Domain.Tests;

/// <summary>
/// The owner's own label for who owes a payment. It is never matched on and
/// never shown to the payer, so the only rules are normalization.
/// </summary>
public class PaymentPayerNameTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static Payment CreatePayment(string? payerName = null) =>
		Payment.Create(
			Guid.NewGuid(),
			120m,
			"EUR",
			"PAYX7K29Q4M",
			Now,
			TimeSpan.FromDays(1),
			payerName: payerName
		);

	[Fact]
	public void Create_WithoutPayerName_LeavesItNull()
	{
		Assert.Null(CreatePayment().PayerName);
	}

	[Fact]
	public void Create_TrimsPayerName()
	{
		Assert.Equal("Marco B.", CreatePayment("  Marco B.  ").PayerName);
	}

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	public void Create_TreatsBlankPayerNameAsAbsent(string payerName)
	{
		Assert.Null(CreatePayment(payerName).PayerName);
	}

	/// <summary>
	/// The token must stay free of personal information; naming the payer
	/// alongside it must not leak into it.
	/// </summary>
	[Fact]
	public void Create_KeepsPayerNameOutOfTheToken()
	{
		var payment = CreatePayment("Marco Bianchi");

		Assert.DoesNotContain("Marco", payment.Token, StringComparison.OrdinalIgnoreCase);
		Assert.DoesNotContain("Bianchi", payment.Token, StringComparison.OrdinalIgnoreCase);
	}
}
