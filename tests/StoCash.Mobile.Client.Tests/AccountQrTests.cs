using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;

namespace StoCash.Mobile.Client.Tests;

public class AccountQrTests
{
	private static PayoutAccountResponse Account(
		string? iban = null,
		string? holder = null,
		string? paypal = null
	) =>
		new(
			Guid.NewGuid(),
			"Conto",
			iban,
			holder,
			null,
			paypal,
			null,
			null,
			true,
			iban is not null,
			null,
			DateTimeOffset.UnixEpoch
		);

	[Fact]
	public void A_bank_account_is_a_transfer_code_with_no_amount()
	{
		var payload = AccountQr.PayloadFor(Account("IT60X0542811101000000123456", "Anna Rossi"))!;
		var lines = payload.Split('\n');

		Assert.Equal("BCD", lines[0]);
		Assert.Equal("Anna Rossi", lines[5]);
		Assert.Equal("IT60X0542811101000000123456", lines[6]);
		Assert.Equal("", lines[7]);
	}

	[Fact]
	public void A_bank_account_with_no_holder_cannot_be_scanned() =>
		Assert.Null(AccountQr.PayloadFor(Account("IT60X0542811101000000123456")));

	[Fact]
	public void A_handle_account_is_its_payment_link() =>
		Assert.Equal(
			"https://paypal.me/annarossi",
			AccountQr.PayloadFor(Account(paypal: "annarossi"))
		);
}
