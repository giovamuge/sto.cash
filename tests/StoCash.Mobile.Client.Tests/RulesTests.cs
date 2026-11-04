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
	public void Link_names_fold_as_typed(string input, string expected) =>
		Assert.Equal(expected, LinkSlug.From(input));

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
