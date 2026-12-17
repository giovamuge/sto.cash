namespace StoCash.Domain.Tests;

/// <summary>A token in a reference someone typed, however they typed it.</summary>
public sealed class PaymentTokenTextTests
{
	[Theory]
	[InlineData("Cena PAYX7K29Q4M grazie", "PAYX7K29Q4M")]
	[InlineData("pay-x7k2 9q4m", "PAYX7K29Q4M")]
	[InlineData("Rif. PAY X7K29Q4M", "PAYX7K29Q4M")]
	public void A_mangled_token_is_found(string reference, string token) =>
		Assert.Equal(token, PaymentTokenText.FindIn(reference));

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("affitto gennaio")]
	public void No_token_is_none(string? reference) =>
		Assert.Null(PaymentTokenText.FindIn(reference));

	/// <summary>The reference is the payer's text: its length must never size the buffer.</summary>
	[Fact]
	public void A_reference_of_megabytes_is_read_within_its_cap() =>
		Assert.Null(PaymentTokenText.FindIn(new string('9', 4_000_000) + "PAYX7K29Q4M"));
}
