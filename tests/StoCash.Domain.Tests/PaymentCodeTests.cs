using StoCash.Domain.Codes;

namespace StoCash.Domain.Tests;

public class PaymentCodeTests
{
	private static readonly DateTimeOffset Now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

	private static PaymentCode Code(
		int maxQuantity = 1,
		DateTimeOffset? until = null,
		int? max = null
	) =>
		PaymentCode.Create(
			Guid.NewGuid(),
			" corso25 ",
			new PaymentCodeTerms(" Quota corso ", 25m, "eur", null, maxQuantity, until, max),
			Now
		);

	[Fact]
	public void Create_NormalizesCodeTitleAndCurrency()
	{
		var code = Code();

		Assert.Equal("CORSO25", code.Code);
		Assert.Equal("Quota corso", code.Title);
		Assert.Equal("EUR", code.Currency);
		Assert.True(code.IsActive);
	}

	[Theory]
	[InlineData("ab")]
	[InlineData("CORSO-25")]
	[InlineData("avatar")]
	[InlineData("ABCDEFGHIJKLMNOPQRSTU")]
	public void Create_RefusesACodeThatCannotTravelInALink(string value) =>
		Assert.Throws<ArgumentException>(() =>
			PaymentCode.Create(
				Guid.NewGuid(),
				value,
				new PaymentCodeTerms("Quota", 25m, "EUR"),
				Now
			)
		);

	[Theory]
	[InlineData(0)]
	[InlineData(100)]
	public void Create_RefusesAMaxQuantityOutOfRange(int maxQuantity) =>
		Assert.Throws<ArgumentException>(() => Code(maxQuantity));

	[Fact]
	public void AmountFor_MultipliesWithinTheMaximum_AndRefusesBeyondIt()
	{
		var code = Code(maxQuantity: 3);

		Assert.Equal(75m, code.AmountFor(3));
		Assert.Null(code.AmountFor(0));
		Assert.Null(code.AmountFor(4));
	}

	[Fact]
	public void TryIssue_StopsAtTheLimit()
	{
		var code = Code(max: 2);

		Assert.True(code.TryIssue(Now));
		Assert.True(code.TryIssue(Now));
		Assert.False(code.TryIssue(Now));
		Assert.Equal(CodeAvailability.SoldOut, code.AvailabilityAt(Now));
		Assert.Equal(2, code.IssuedCount);
	}

	[Fact]
	public void AvailabilityAt_EndsAtValidUntil_AndWhenSwitchedOff()
	{
		var code = Code(until: Now.AddDays(1));

		Assert.Equal(CodeAvailability.Available, code.AvailabilityAt(Now));
		Assert.Equal(CodeAvailability.Expired, code.AvailabilityAt(Now.AddDays(1)));

		code.Update("CORSO25", new PaymentCodeTerms("Quota", 25m, "EUR"), false, Now);
		Assert.Equal(CodeAvailability.Inactive, code.AvailabilityAt(Now));
		Assert.False(code.TryIssue(Now));
	}
}
