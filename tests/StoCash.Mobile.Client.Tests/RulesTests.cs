using StoCash.Domain.Mailboxes;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;

namespace StoCash.Mobile.Client.Tests;

/// <summary>
/// The console's rules, ported from its TypeScript. The cases are the web
/// tests' own, so the two implementations are held to the same answers.
/// </summary>
public class RulesTests
{
	[Theory]
	[InlineData("42,50", 42.50)]
	[InlineData("42.50", 42.50)]
	[InlineData("1.234,56", 1234.56)]
	[InlineData("1,234.56", 1234.56)]
	[InlineData(" 120 ", 120)]
	[InlineData("1 234,56", 1234.56)]
	[InlineData("1.234.567,89", 1234567.89)]
	[InlineData("0,99", 0.99)]
	public void Amounts_read_in_either_convention(string input, double expected) =>
		Assert.Equal((decimal)expected, AmountParser.Parse(input));

	[Theory]
	[InlineData("")]
	[InlineData("0")]
	[InlineData("-5")]
	[InlineData("abc")]
	[InlineData("12e3")]
	[InlineData("4,,5")]
	[InlineData("1.2.3,4,5")]
	public void Nonsense_is_no_amount(string input) => Assert.Null(AmountParser.Parse(input));

	/// <summary>The web tests' own "refuses to guess" cases.</summary>
	[Theory]
	[InlineData("1,999")]
	[InlineData("1.234")]
	[InlineData("1.234,567")]
	[InlineData(",50")]
	[InlineData("5.")]
	[InlineData("1.234.567")]
	public void An_ambiguous_amount_is_refused_rather_than_guessed(string input) =>
		Assert.Null(AmountParser.Parse(input));

	[Fact]
	public void An_IBAN_is_recognised_however_it_was_typed_and_checked()
	{
		var detected = PayoutInput.Detect("it60 x054 2811 1010 0000 0123 456");

		Assert.Equal(
			new DetectedPayout(PayoutKind.Bank, "IT60X0542811101000000123456", true),
			detected
		);
		Assert.False(PayoutInput.Detect("IT60X0542811101000000123465")!.Valid);
	}

	[Theory]
	[InlineData("https://paypal.me/annarossi", PayoutKind.PayPal)]
	[InlineData("paypal.me/annarossi/10EUR", PayoutKind.PayPal)]
	[InlineData("https://www.paypal.com/paypalme/annarossi", PayoutKind.PayPal)]
	[InlineData("https://revolut.me/annarossi", PayoutKind.Revolut)]
	[InlineData("revolut.me/@annarossi?amount=5", PayoutKind.Revolut)]
	[InlineData("https://www.satispay.com/app/pay/annarossi", PayoutKind.Satispay)]
	public void Links_are_read_as_their_service(string input, PayoutKind kind) =>
		Assert.Equal(new DetectedPayout(kind, "annarossi", true), PayoutInput.Detect(input));

	[Theory]
	[InlineData("anna")]
	[InlineData("hello world")]
	[InlineData("https://example.com/anna")]
	[InlineData("https://paypal.me.evil.tld/anna")]
	public void Anything_else_is_left_undecided(string input) =>
		Assert.Null(PayoutInput.Detect(input));

	[Fact]
	public void The_bank_is_named_from_the_IBAN_curated_first_then_the_register()
	{
		Assert.Equal(
			"Intesa Sanpaolo",
			BankDirectory.FromIban("IT60X0306911101000000123456")!.Name
		);
		Assert.Equal(
			"@intesasanpaolo.com",
			BankDirectory.FromIban("IT60X0306911101000000123456")!.SenderPattern
		);
		Assert.Equal("Aareal Bank AG", BankDirectory.FromIban("IT60X0309711101000000123456")!.Name);
		Assert.Null(BankDirectory.FromIban("DE89370400440532013000"));
	}

	[Fact]
	public void Links_carry_an_amount_only_where_it_is_safe()
	{
		Assert.Equal("https://paypal.me/anna/42.50EUR", PaymentLinks.PayPal("anna", 42.5m));
		Assert.Equal("https://paypal.me/anna/42.50USD", PaymentLinks.PayPal("anna", 42.5m, "usd"));
		Assert.Equal("https://revolut.me/anna", PaymentLinks.For(PayoutKind.Revolut, "anna", 10m));
		Assert.DoesNotContain("10", PaymentLinks.For(PayoutKind.Satispay, "anna", 10m));
		Assert.Contains("a%2F..%2Fb", PaymentLinks.PayPal("a/../b"));
	}

	[Theory]
	[InlineData("Mario Rossì", "mario-rossi")]
	[InlineData("  Anna  & Co. ", "anna-co")]
	[InlineData("ÀÉÎ", "aei")]
	// A Devanagari virama is a non-spacing mark outside U+0300–U+036F.
	[InlineData("a\u094Db", "ab")]
	public void Link_names_fold_as_typed(string input, string expected) =>
		Assert.Equal(expected, LinkSlug.From(input));

	[Fact]
	public void A_link_name_stops_at_32_characters_without_a_hanging_dash()
	{
		Assert.Equal(new string('a', 31), LinkSlug.From($"{new string('a', 31)} b"));
		Assert.Equal(32, LinkSlug.From(new string('x', 40)).Length);
	}

	private static PayoutAccountResponse Account(
		string? iban = null,
		string? payPal = null,
		string? revolut = null,
		string? satispay = null
	) =>
		new(
			Guid.NewGuid(),
			"Test",
			iban,
			null,
			null,
			payPal,
			satispay,
			revolut,
			false,
			false,
			null,
			DateTimeOffset.UnixEpoch
		);

	/// <summary>The web tests' displayKindOf cases.</summary>
	[Fact]
	public void An_account_shows_as_the_method_it_carries_a_transfer_first_and_by_default()
	{
		Assert.Equal(
			PayoutKind.Bank,
			PayoutKinds.Of(Account(iban: "IT60X0542811101000000123456", payPal: "anna"))
		);
		Assert.Equal(PayoutKind.Revolut, PayoutKinds.Of(Account(revolut: "anna")));
		Assert.Equal(PayoutKind.Satispay, PayoutKinds.Of(Account(satispay: "anna")));
		Assert.Equal(PayoutKind.Bank, PayoutKinds.Of(Account()));
	}

	[Fact]
	public void Probe_phrases_are_read_one_per_line_and_blank_lines_dropped() =>
		Assert.Equal(
			["bonifico", "accredito"],
			ProbeKeywords.Read(" bonifico \r\n\r\naccredito\n   \n")
		);

	/// <summary>The web tests' checkPhrases cases.</summary>
	[Fact]
	public void Probe_phrases_are_five_of_sixty_characters()
	{
		static List<string> Phrases(int count, int length = 5) =>
			[.. Enumerable.Range(0, count).Select(index => index.ToString().PadRight(length, 'x'))];

		Assert.Equal(ProbeKeywordProblem.Required, ProbeKeywords.Check([], required: true));
		Assert.Null(ProbeKeywords.Check([], required: false));
		Assert.Null(ProbeKeywords.Check(Phrases(5, 60), required: true));
		Assert.Equal(ProbeKeywordProblem.TooLong, ProbeKeywords.Check(Phrases(6), required: true));
		Assert.Equal(
			ProbeKeywordProblem.TooLong,
			ProbeKeywords.Check(Phrases(1, 61), required: true)
		);
		Assert.Equal(5, ConnectedMailbox.MaxProbeKeywords);
		Assert.Equal(60, ConnectedMailbox.MaxProbeKeywordLength);
	}

	/// <summary>The web tests' matchesSender cases.</summary>
	[Theory]
	[InlineData("@intesasanpaolo.com", "noreply@intesasanpaolo.com", true)]
	[InlineData("@intesasanpaolo.com", "noreply@Notifiche.IntesaSanpaolo.com", true)]
	[InlineData("intesasanpaolo.com", "noreply@intesasanpaolo.com", true)]
	[InlineData("service@paypal.com", "SERVICE@paypal.com", true)]
	[InlineData("service@paypal.com", "other@paypal.com", false)]
	[InlineData("@intesasanpaolo.com", "noreply@intesasanpaolo.com.attacker.tld", false)]
	[InlineData("@intesasanpaolo.com", "noreply@evilintesasanpaolo.com", false)]
	[InlineData("@bank.example", "noreply@notbank.example", false)]
	[InlineData("@bank.example", "no-at-sign", false)]
	[InlineData("", "noreply@bank.example", false)]
	[InlineData("@", "noreply@bank.example", false)]
	public void A_sender_matches_at_a_domain_boundary_only(
		string pattern,
		string from,
		bool expected
	) => Assert.Equal(expected, SenderMatch.Matches(pattern, from));

	/// <summary>The web tests' verdictOf cases.</summary>
	[Theory]
	[InlineData("Matched", InboxVerdict.Settled)]
	[InlineData("AlreadyPaid", InboxVerdict.Settled)]
	[InlineData("ReviewRequired", InboxVerdict.Review)]
	[InlineData("Ambiguous", InboxVerdict.Review)]
	[InlineData("NotATransaction", InboxVerdict.NotATransaction)]
	[InlineData("SomethingNew", InboxVerdict.Unmatched)]
	[InlineData(null, InboxVerdict.Unmatched)]
	public void A_bank_notice_is_read_by_its_outcome(string? outcome, InboxVerdict expected) =>
		Assert.Equal(expected, InboxRules.VerdictOf(InboxEntryKind.Notification, outcome));

	[Fact]
	public void A_verdict_is_named_as_the_catalogue_names_it()
	{
		var catalogue = MessageCatalog.Language("en");

		foreach (var verdict in Enum.GetValues<InboxVerdict>())
		{
			Assert.NotEqual(
				$"inbox.outcome.{verdict.Key()}",
				catalogue.Get($"inbox.outcome.{verdict.Key()}")
			);
		}
	}

	[Fact]
	public void Only_a_bank_notice_has_a_verdict()
	{
		Assert.Null(InboxRules.VerdictOf(InboxEntryKind.ProviderMessage, null));
		Assert.Null(InboxRules.VerdictOf(InboxEntryKind.VerificationProbe, null));
	}

	private static InboxEntryResponse Notice(
		string from,
		Guid? source = null,
		InboxEntryKind kind = InboxEntryKind.Notification
	) =>
		new(
			Guid.NewGuid(),
			Guid.NewGuid(),
			from,
			null,
			DateTimeOffset.UnixEpoch,
			kind,
			null,
			null,
			source,
			null
		);

	/// <summary>The web tests' isUnrecognised cases.</summary>
	[Fact]
	public void A_notice_from_no_known_sender_is_flagged()
	{
		string[] senders = ["@intesasanpaolo.com"];

		Assert.True(InboxRules.IsUnrecognised(Notice("noreply@other.example"), senders));
		Assert.True(InboxRules.IsUnrecognised(Notice("noreply@evilintesasanpaolo.com"), senders));
		Assert.False(InboxRules.IsUnrecognised(Notice("noreply@intesasanpaolo.com"), senders));
		Assert.False(
			InboxRules.IsUnrecognised(Notice("noreply@other.example", Guid.NewGuid()), senders)
		);
		Assert.False(
			InboxRules.IsUnrecognised(
				Notice("x@y.example", kind: InboxEntryKind.ProviderMessage),
				senders
			)
		);
	}

	[Fact]
	public void The_catalog_is_the_consoles_file()
	{
		Assert.Equal(8, BankCatalog.All.Count);
		Assert.Equal("intesa-sanpaolo", BankCatalog.All[0].Id);
		Assert.Equal(["bonifico in entrata", "accredito"], BankCatalog.All[0].ContentKeywords);
		Assert.Equal("Importo", BankCatalog.All[0].AmountLabel);
		Assert.Null(BankCatalog.All.Single(bank => bank.Id == "satispay").AmountLabel);
	}

	[Fact]
	public void Every_catalog_sender_names_a_whole_domain() =>
		Assert.All(
			BankCatalog.All,
			bank => Assert.Matches(@"^@?[a-z0-9-]+(\.[a-z0-9-]+)+$", bank.SenderPattern)
		);
}

public class LinkQrTests
{
	[Fact]
	public void A_link_becomes_a_PNG()
	{
		var png = StoCash.Mobile.Client.Rules.LinkQr.Png("https://sto.cash/pay/PAYX7K29Q4M");

		Assert.Equal([0x89, 0x50, 0x4E, 0x47], png[..4]);
	}
}
