using StoCash.Domain.Payouts;

namespace StoCash.Domain.Tests;

public class PayoutAccountTests
{
	private static readonly DateTimeOffset Now = new(2026, 3, 14, 15, 9, 26, TimeSpan.Zero);
	private const string Iban = "IT60 X054 2811 1010 0000 0123 456";

	private static PayoutAccount Create(PayoutDetails details) =>
		PayoutAccount.Create(Guid.NewGuid(), "Main", Now, details);

	[Fact]
	public void Create_NormalizesTheIbanForComparison()
	{
		var account = Create(new PayoutDetails(Iban: Iban, HolderName: "Anna Rossi"));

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
		Assert.Throws<ArgumentException>(() => Create(new PayoutDetails(Iban: Iban)));
	}

	[Fact]
	public void Create_RefusesAnAccountWithNoWayToBePaid()
	{
		Assert.Throws<ArgumentException>(() => Create(new PayoutDetails()));
	}

	[Fact]
	public void Create_AcceptsAHandleOnlyAccount()
	{
		var account = Create(new PayoutDetails(PayPalHandle: "annarossi"));

		Assert.Equal("annarossi", account.PayPalHandle);
		Assert.False(account.SupportsSepaQr);
	}

	[Fact]
	public void Create_AcceptsARevolutOnlyAccount()
	{
		var account = Create(new PayoutDetails(RevolutHandle: "https://revolut.me/annarossi"));

		Assert.Equal("annarossi", account.RevolutHandle);
	}

	/// <summary>
	/// People paste whatever they have to hand — the profile URL, an @handle,
	/// or the bare name. All of them mean the same account.
	/// </summary>
	[Theory]
	[InlineData("annarossi")]
	[InlineData("@annarossi")]
	[InlineData("https://paypal.me/annarossi")]
	[InlineData("  paypal.me/annarossi  ")]
	[InlineData("https://paypal.me/annarossi/")]
	[InlineData("https://paypal.me/annarossi?locale.x=it_IT")]
	public void Create_ReducesAnyPastedFormToTheHandle(string pasted)
	{
		var account = Create(new PayoutDetails(PayPalHandle: pasted));

		Assert.Equal("annarossi", account.PayPalHandle);
	}

	[Fact]
	public void Create_RejectsAMalformedIban()
	{
		Assert.Throws<ArgumentException>(() =>
			Create(new PayoutDetails(Iban: "not-an-iban", HolderName: "Anna Rossi"))
		);
	}

	/// <summary>
	/// One transposed digit keeps the shape valid; only the check digits catch
	/// it, and on a payout account that is the difference between being paid
	/// and a bounced transfer.
	/// </summary>
	[Fact]
	public void Create_RejectsAnIbanWithWrongCheckDigits()
	{
		Assert.Throws<ArgumentException>(() =>
			Create(new PayoutDetails(Iban: "IT60X0542811101000000123465", HolderName: "Anna Rossi"))
		);
	}

	[Fact]
	public void Create_RejectsAnEmptyOwner()
	{
		Assert.Throws<ArgumentException>(() =>
			PayoutAccount.Create(Guid.Empty, "Main", Now, new PayoutDetails(PayPalHandle: "a"))
		);
	}

	[Fact]
	public void Update_ReplacesEveryMethodAndDropsTheBankDetailsWithTheIban()
	{
		var account = Create(new PayoutDetails(Iban: Iban, HolderName: "Anna", Bic: "BPMOIT22"));

		account.Update("PayPal", new PayoutDetails(HolderName: "Anna", PayPalHandle: "anna"));

		Assert.Equal("PayPal", account.DisplayName);
		Assert.Null(account.Iban);
		Assert.Null(account.HolderName);
		Assert.Null(account.Bic);
		Assert.Equal("anna", account.PayPalHandle);
	}

	[Fact]
	public void Update_LeavesTheAccountUntouchedWhenRejected()
	{
		var account = Create(new PayoutDetails(PayPalHandle: "anna"));

		Assert.Throws<ArgumentException>(() => account.Update("Broken", new PayoutDetails()));

		Assert.Equal("Main", account.DisplayName);
		Assert.Equal("anna", account.PayPalHandle);
	}
}
