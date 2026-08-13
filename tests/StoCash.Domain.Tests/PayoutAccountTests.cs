using StoCash.Domain.Payouts;

namespace StoCash.Domain.Tests;

public class PayoutAccountTests
{
	private static readonly DateTimeOffset Now = new(2026, 3, 14, 15, 9, 26, TimeSpan.Zero);
	private const string Iban = "IT60 X054 2811 1010 0000 0123 456";

	[Fact]
	public void Create_NormalizesTheIbanForComparison()
	{
		var account = PayoutAccount.Create(
			Guid.NewGuid(),
			"Main",
			Now,
			iban: Iban,
			holderName: "Anna Rossi"
		);

		Assert.Equal("IT60X0542811101000000123456", account.Iban);
		Assert.True(account.SupportsSepaQr);
	}

	/// <summary>
	/// EPC069-12 makes the beneficiary name mandatory, so an IBAN without one
	/// could never produce a QR — better to refuse it than to silently render
	/// a page with a missing method.
	/// </summary>
	[Fact]
	public void Create_RefusesAnIbanWithNoHolderName()
	{
		Assert.Throws<ArgumentException>(() =>
			PayoutAccount.Create(Guid.NewGuid(), "Main", Now, iban: Iban)
		);
	}

	[Fact]
	public void Create_RefusesAnAccountWithNoWayToBePaid()
	{
		Assert.Throws<ArgumentException>(() => PayoutAccount.Create(Guid.NewGuid(), "Empty", Now));
	}

	[Fact]
	public void Create_AcceptsAHandleOnlyAccount()
	{
		var account = PayoutAccount.Create(
			Guid.NewGuid(),
			"PayPal only",
			Now,
			payPalHandle: "annarossi"
		);

		Assert.Equal("annarossi", account.PayPalHandle);
		Assert.False(account.SupportsSepaQr);
	}

	/// <summary>
	/// People paste whatever they have to hand — the profile URL, an @handle,
	/// or the bare name. All three mean the same account.
	/// </summary>
	[Theory]
	[InlineData("annarossi")]
	[InlineData("@annarossi")]
	[InlineData("https://paypal.me/annarossi")]
	[InlineData("  paypal.me/annarossi  ")]
	public void Create_ReducesAnyPastedFormToTheHandle(string pasted)
	{
		var account = PayoutAccount.Create(Guid.NewGuid(), "Main", Now, payPalHandle: pasted);

		Assert.Equal("annarossi", account.PayPalHandle);
	}

	[Fact]
	public void Create_RejectsAMalformedIban()
	{
		Assert.Throws<ArgumentException>(() =>
			PayoutAccount.Create(
				Guid.NewGuid(),
				"Main",
				Now,
				iban: "not-an-iban",
				holderName: "Anna Rossi"
			)
		);
	}

	[Fact]
	public void Create_RejectsAnEmptyOwner()
	{
		Assert.Throws<ArgumentException>(() =>
			PayoutAccount.Create(Guid.Empty, "Main", Now, payPalHandle: "annarossi")
		);
	}
}
