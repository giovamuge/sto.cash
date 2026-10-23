namespace StoCash.Domain.Tests;

/// <summary>
/// What a payment is for, written for the payer. Only normalization and a
/// length bound apply: it is shown, never matched.
/// </summary>
public class PaymentDescriptionTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static Payment CreatePayment(string? description) =>
		Payment.Create(
			Guid.NewGuid(),
			20m,
			"EUR",
			"PAYX7K29Q4M",
			Now,
			TimeSpan.FromDays(1),
			description: description
		);

	[Fact]
	public void Create_TrimsTheDescription()
	{
		Assert.Equal("Cena di sabato", CreatePayment("  Cena di sabato ").Description);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public void Create_TreatsABlankDescriptionAsAbsent(string? description)
	{
		Assert.Null(CreatePayment(description).Description);
	}

	[Fact]
	public void Create_RefusesADescriptionLongerThanAPhoneScreen()
	{
		var tooLong = new string('x', Payment.DescriptionMaxLength + 1);

		Assert.Throws<ArgumentException>(() => CreatePayment(tooLong));
	}
}
