using System.Text.RegularExpressions;

namespace StoCash.Domain.Tests;

public partial class PaymentTokenGeneratorTests
{
	[Fact]
	public void Generate_ProducesExpectedFormat()
	{
		var token = PaymentTokenGenerator.Generate();

		Assert.Matches(TokenFormat(), token);
	}

	[Fact]
	public void Generate_ProducesUniqueTokensAcrossManyCalls()
	{
		var tokens = Enumerable
			.Range(0, 2000)
			.Select(_ => PaymentTokenGenerator.Generate())
			.ToHashSet();

		Assert.Equal(2000, tokens.Count);
	}

	[GeneratedRegex(@"^PAY[0-9A-HJKMNPQRSTVWXYZ]{8}$")]
	private static partial Regex TokenFormat();
}
