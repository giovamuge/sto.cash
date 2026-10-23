using System.Xml.Linq;

namespace StoCash.Email.Tests;

public class GmailFilterGeneratorTests
{
	private static readonly Guid SourceId = Guid.Parse("11111111-2222-3333-4444-555555555555");
	private static readonly DateTimeOffset UpdatedAt = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

	private static readonly GmailFilterGenerator Generator = new();

	private static string Generate(IReadOnlyList<string>? contentKeywords = null) =>
		Generator.Generate(
			new MailFilterRequest(
				SourceId,
				"@intesasanpaolo.it",
				contentKeywords ?? [],
				"ingestion@stocash.example",
				"you@gmail.com",
				UpdatedAt
			)
		);

	[Fact]
	public void Generate_ProducesWellFormedXml()
	{
		var document = XDocument.Parse(Generate());

		Assert.Equal("feed", document.Root!.Name.LocalName);
	}

	[Fact]
	public void Generate_IncludesRequiredAtomElements()
	{
		// Atom (RFC 4287) requires id/updated on both the feed and each entry;
		// Gmail's import rejected an earlier version of this generator that omitted them.
		var xml = Generate();
		var document = XDocument.Parse(xml);
		XNamespace atom = "http://www.w3.org/2005/Atom";

		Assert.NotNull(document.Root!.Element(atom + "id"));
		Assert.NotNull(document.Root.Element(atom + "updated"));
		Assert.NotNull(document.Root.Element(atom + "author"));

		var entry = document.Root.Element(atom + "entry")!;
		Assert.NotNull(entry.Element(atom + "id"));
		Assert.NotNull(entry.Element(atom + "updated"));
		Assert.NotNull(entry.Element(atom + "content"));
	}

	[Fact]
	public void Generate_IncludesSenderPatternForwardAddressAccountEmailAndVerifyMarker()
	{
		var xml = Generate();

		Assert.Contains("@intesasanpaolo.it", xml);
		Assert.Contains("ingestion@stocash.example", xml);
		Assert.Contains("you@gmail.com", xml);
		Assert.Contains(FilterMarker.VerifyMarker, xml);
		Assert.Contains("forwardTo", xml);
	}

	/// <summary>
	/// Gmail does not forward a message it filed as spam, and reports nothing
	/// when it doesn't. Without this property a bank notification classified
	/// as spam silently never arrives — and neither does the verification
	/// probe, so the source never even connects to reveal the problem.
	/// </summary>
	[Fact]
	public void Generate_MarksMatchesAsNeverSpam()
	{
		var document = XDocument.Parse(Generate());
		XNamespace atom = "http://www.w3.org/2005/Atom";
		XNamespace apps = "http://schemas.google.com/apps/2006";

		var property = document
			.Root!.Element(atom + "entry")!
			.Elements(apps + "property")
			.Single(element => (string?)element.Attribute("name") == "shouldNeverSpam");

		Assert.Equal("true", (string?)property.Attribute("value"));
	}

	[Fact]
	public void Generate_WithoutKeywords_UsesCompactFromOrSubjectQuery()
	{
		var xml = Generate();

		Assert.Contains("from:@intesasanpaolo.it OR subject:", xml);
		// No redundant parentheses around a single from: value.
		Assert.DoesNotContain("from:(@intesasanpaolo.it)", xml);
	}

	[Fact]
	public void Generate_WithContentKeywords_UsesCurlyBraceOrShorthand()
	{
		var xml = Generate(["bonifico in entrata", "pagamento ricevuto", "importo"]);

		// {a b c} is Gmail's documented shorthand for (a OR b OR c) — shorter and avoids
		// repeating the "OR" keyword between every keyword. The double quotes stay raw
		// (not &quot; entities): the attribute is single-quote delimited, so only '
		// needs escaping there, matching how real Gmail exports look.
		Assert.Contains("{\"bonifico in entrata\" \"pagamento ricevuto\" importo}", xml);
		Assert.DoesNotContain("entrata\" OR \"pagamento", xml);
	}

	[Fact]
	public void Generate_QuotesOnlyMultiWordKeywords()
	{
		var xml = Generate(["bonifico", "pagamento ricevuto"]);

		Assert.Contains("{bonifico \"pagamento ricevuto\"}", xml);
	}

	[Fact]
	public void Generate_KeepsSenderAndKeywordsGroupedSeparatelyFromMarker()
	{
		// (from:X {keywords}) OR subject:Y — the AND between sender and keywords must
		// stay scoped away from the marker OR, otherwise any keyword alone would match.
		var xml = Generate(["importo"]);

		Assert.Contains("(from:@intesasanpaolo.it {importo}) OR subject:", xml);
	}

	[Fact]
	public void Generate_EscapesXmlSpecialCharacters()
	{
		var xml = Generator.Generate(
			new MailFilterRequest(
				SourceId,
				"@bank.example",
				[],
				"a&b@stocash.example",
				"you@gmail.com",
				UpdatedAt
			)
		);

		var document = XDocument.Parse(xml); // throws if malformed
		Assert.Contains("a&amp;b@stocash.example", xml);
		Assert.NotNull(document);
	}
}
