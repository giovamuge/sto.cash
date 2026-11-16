using StoCash.Mobile.Client.Rules;

namespace StoCash.Mobile.Client.Tests;

/// <summary>The console's own catalogue, as the phone reads it.</summary>
public class MessageCatalogTests
{
	[Fact]
	public void Both_languages_carry_the_same_keys()
	{
		var italian = MessageCatalog.Language("it");
		var english = MessageCatalog.Language("en");

		Assert.True(italian.Count > 300);
		Assert.Empty(italian.Keys.Except(english.Keys));
		Assert.Empty(english.Keys.Except(italian.Keys));
	}

	[Fact]
	public void Nested_keys_read_by_their_dotted_path() =>
		Assert.Equal("Conti", MessageCatalog.Language("it").Get("payoutMethods.title"));

	[Fact]
	public void Placeholders_are_filled() =>
		Assert.Equal(
			"Continua con PayPal",
			MessageCatalog.Language("it").Get("payoutMethods.quick.continue", ("method", "PayPal"))
		);

	[Theory]
	[InlineData(1, "1 pagamento da verificare")]
	[InlineData(3, "3 pagamenti da verificare")]
	public void Plurals_pick_their_branch(int count, string expected) =>
		Assert.Equal(
			expected,
			MessageCatalog.Language("it").Get("payments.reviewBanner", ("count", count))
		);

	[Fact]
	public void A_missing_key_shows_as_itself() =>
		Assert.Equal("nope.nothing", MessageCatalog.Language("en").Get("nope.nothing"));

	/// <summary>
	/// A placeholder nobody supplied is written back as it was — the same
	/// visible failure the web has — and the rest of the sentence still reads.
	/// </summary>
	[Fact]
	public void A_placeholder_nobody_supplied_stays_visible() =>
		Assert.Equal(
			"Continua con {method}",
			MessageCatalog.Language("it").Get("payoutMethods.quick.continue")
		);

	/// <summary>A value the template never names changes nothing.</summary>
	[Fact]
	public void A_value_the_template_does_not_name_is_ignored() =>
		Assert.Equal(
			"Continua con PayPal",
			MessageCatalog
				.Language("it")
				.Get("payoutMethods.quick.continue", ("other", 1), ("method", "PayPal"))
		);
}
