using System.Xml.Linq;

namespace StoCash.Email.Tests;

/// <summary>
/// A mailbox connected with several banks imports one rule, not one per bank:
/// every bank's sender ORed with the verification marker, so the probe that
/// comes back through it proves the rule all of them share.
/// </summary>
public class MailFilterSeveralBanksTests
{
	private static readonly MailFilterRequest Request = new(
		Guid.Parse("11111111-2222-3333-4444-555555555555"),
		[
			new MailFilterSender("@intesasanpaolo.com", []),
			new MailFilterSender("@fineco.it", ["bonifico"]),
		],
		"ingest@stocash.example",
		"you@gmail.com",
		new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero)
	);

	[Fact]
	public void Gmail_puts_every_bank_in_one_entry()
	{
		var document = XDocument.Parse(new GmailFilterGenerator().Generate(Request));
		XNamespace atom = "http://www.w3.org/2005/Atom";

		var entry = Assert.Single(document.Root!.Elements(atom + "entry"));
		var query = entry
			.Elements()
			.Single(element => (string?)element.Attribute("name") == "hasTheWord")
			.Attribute("value")!
			.Value;
		Assert.Equal(
			$"from:@intesasanpaolo.com OR (from:@fineco.it {{bonifico}}) OR subject:\"{FilterMarker.VerifyMarker}\"",
			query
		);
	}

	[Fact]
	public void Sieve_matches_any_bank_or_the_marker()
	{
		var script = new SieveFilterGenerator().Generate(Request);

		Assert.Contains("\"@intesasanpaolo.com\"", script);
		Assert.Contains("\"@fineco.it\"", script);
		Assert.Contains("body :contains \"bonifico\"", script);
		Assert.Contains("require [\"copy\", \"body\"];", script);
		Assert.Contains(FilterMarker.VerifyMarker, script);
	}

	[Fact]
	public void Manual_instructions_name_every_bank()
	{
		var text = new ManualFilterGenerator().Generate(Request);

		Assert.Contains("mittente contiene \"@intesasanpaolo.com\" OPPURE", text);
		Assert.Contains("mittente contiene \"@fineco.it\" E il corpo", text);
		Assert.Contains(FilterMarker.VerifyMarker, text);
	}
}
