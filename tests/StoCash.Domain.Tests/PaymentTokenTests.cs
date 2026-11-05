using StoCash.Domain.Payments;

namespace StoCash.Domain.Tests;

public class PaymentTokenTests
{
	[Theory]
	[InlineData("PAYX7K29Q4M", "PAYX7K29Q4M")]
	[InlineData("PAY-X7K29Q4M", "PAYX7K29Q4M")]
	[InlineData("  pay-x7k29q4m ", "PAYX7K29Q4M")]
	public void Displayed_and_retyped_forms_normalize_to_the_stored_one(
		string given,
		string expected
	) => Assert.Equal(expected, PaymentToken.Normalize(given));
}
