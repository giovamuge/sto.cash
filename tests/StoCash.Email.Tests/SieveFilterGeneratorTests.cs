namespace StoCash.Email.Tests;

public class SieveFilterGeneratorTests
{
	private static readonly SieveFilterGenerator Generator = new();

	private static string Generate(
		string senderPattern,
		IReadOnlyList<string> contentKeywords,
		string forwardTo
	) =>
		Generator.Generate(
			new MailFilterRequest(
				Guid.Empty,
				senderPattern,
				contentKeywords,
				forwardTo,
				"you@gmail.com",
				DateTimeOffset.UnixEpoch
			)
		);

	[Fact]
	public void Generate_IncludesSenderPatternForwardAddressAndVerifyMarker()
	{
		var script = Generate("@intesasanpaolo.it", [], "ingestion@stocash.example");

		Assert.Contains("@intesasanpaolo.it", script);
		Assert.Contains("ingestion@stocash.example", script);
		Assert.Contains(FilterMarker.VerifyMarker, script);
		Assert.Contains("redirect :copy", script);
		Assert.Contains("require [\"copy\"];", script);
	}

	[Fact]
	public void Generate_WithoutKeywords_DoesNotRequireBodyExtension()
	{
		var script = Generate("@intesasanpaolo.it", [], "ingestion@stocash.example");

		Assert.DoesNotContain("\"body\"", script);
		Assert.DoesNotContain("body :contains", script);
	}

	[Fact]
	public void Generate_WithContentKeywords_RequiresBodyExtensionAndMatchesAnyKeyword()
	{
		var script = Generate(
			"@intesasanpaolo.it",
			["bonifico in entrata", "pagamento ricevuto"],
			"ingestion@stocash.example"
		);

		Assert.Contains("require [\"copy\", \"body\"];", script);
		Assert.Contains("body :contains \"bonifico in entrata\"", script);
		Assert.Contains("body :contains \"pagamento ricevuto\"", script);
		Assert.Contains("allof(", script);
		Assert.Contains("anyof(", script);
	}

	[Fact]
	public void Generate_EscapesDoubleQuotesInInput()
	{
		var script = Generate("\"quoted\"@bank.example", [], "ingestion@stocash.example");

		Assert.Contains("\\\"quoted\\\"@bank.example", script);
	}
}
