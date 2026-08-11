using System.Text.RegularExpressions;

namespace StoCash.Domain.Tests;

public partial class VerificationCodeGeneratorTests
{
	[Fact]
	public void Generate_ProducesExpectedFormat()
	{
		var code = VerificationCodeGenerator.Generate();

		Assert.Matches(CodeFormat(), code);
	}

	[Fact]
	public void Generate_ProducesUniqueCodesAcrossManyCalls()
	{
		var codes = Enumerable
			.Range(0, 2000)
			.Select(_ => VerificationCodeGenerator.Generate())
			.ToHashSet();

		Assert.Equal(2000, codes.Count);
	}

	[GeneratedRegex(@"^VRFY[0-9A-HJKMNPQRSTVWXYZ]{8}$")]
	private static partial Regex CodeFormat();
}
