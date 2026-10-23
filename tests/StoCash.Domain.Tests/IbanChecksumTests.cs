using StoCash.Domain.Payouts;

namespace StoCash.Domain.Tests;

public class IbanChecksumTests
{
	[Theory]
	[InlineData("IT60X0542811101000000123456")]
	[InlineData("DE89370400440532013000")]
	[InlineData("GB29NWBK60161331926819")]
	[InlineData("FR1420041010050500013M02606")]
	public void IsValid_AcceptsRealIbans(string iban)
	{
		Assert.True(IbanChecksum.IsValid(iban));
	}

	[Theory]
	[InlineData("IT61X0542811101000000123456")]
	[InlineData("DE89370400440532013001")]
	[InlineData("IT60")]
	[InlineData("IT60X05428-1101000000123456")]
	public void IsValid_RejectsWrongCheckDigitsAndGarbage(string iban)
	{
		Assert.False(IbanChecksum.IsValid(iban));
	}
}
