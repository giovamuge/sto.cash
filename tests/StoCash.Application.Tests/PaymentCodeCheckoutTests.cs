using Microsoft.Extensions.Options;
using StoCash.Application.Codes;
using StoCash.Application.Mailboxes;
using StoCash.Application.Payouts;
using StoCash.Application.Profiles;
using StoCash.Domain.Codes;
using StoCash.Domain.Payments;
using StoCash.Domain.Profiles;

namespace StoCash.Application.Tests;

public class PaymentCodeCheckoutTests : IDisposable
{
	private static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
	private static readonly Guid Anna = Guid.NewGuid();

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _time = new(Now);
	private readonly PaymentCodeService _codes;
	private readonly PaymentCodeCheckout _sut;

	public PaymentCodeCheckoutTests()
	{
		var payments = new PaymentService(
			_database.Context,
			_time,
			Options.Create(new PaymentOptions { Expiration = TimeSpan.FromDays(7) })
		);
		_codes = new PaymentCodeService(_database.Context, _time);
		_sut = new PaymentCodeCheckout(
			_database.Context,
			payments,
			TestPlans.Service(_database.Context, _time),
			_time
		);
	}

	public void Dispose() => _database.Dispose();

	private async Task<PaymentCode> PublishAsync(int maxQuantity = 1, int? maxPayments = null)
	{
		var accounts = new PayoutAccountService(
			_database.Context,
			_time,
			new MailboxRemovalService(_database.Context)
		);
		var account = await accounts.CreateAsync(
			Anna,
			"PayPal",
			new PayoutDetails(PayPalHandle: "anna")
		);
		await new PayeeProfileService(_database.Context, _time).SaveAsync(
			Anna,
			new ProfileDraft("anna", "Anna", null, [account.Id], true)
		);

		var created = await _codes.TryCreateAsync(
			Anna,
			"corso25",
			new PaymentCodeTerms("Quota corso", 25m, "EUR", null, maxQuantity, null, maxPayments)
		);
		return created.Value!;
	}

	[Fact]
	public async Task Request_CreatesAPaymentPricedByTheCode_WithTheLinksLabels()
	{
		var code = await PublishAsync(maxQuantity: 3);

		var result = await _sut.RequestAsync(
			"anna",
			"CORSO25",
			new CodePaymentRequest("ORD123", "Mario Rossi", "mario@example.com", 2)
		);

		Assert.Equal(CodeCheckoutStatus.Ready, result.Status);
		var payment = result.Payment!;
		Assert.Equal(50m, payment.Amount);
		Assert.Equal(Anna, payment.OwnerUserId);
		Assert.Equal(code.Id, payment.PaymentCodeId);
		Assert.Equal("ORD123", payment.Reference);
		Assert.Equal("Mario Rossi", payment.PayerName);
		Assert.False(payment.RemindersEnabled);
	}

	[Fact]
	public async Task Request_WithTheSameReference_ReturnsTheSamePayment()
	{
		await PublishAsync();
		var request = new CodePaymentRequest("ORD123");

		var first = await _sut.RequestAsync("anna", "corso25", request);
		var second = await _sut.RequestAsync("anna", "corso25", request);

		Assert.Equal(first.Payment!.Token, second.Payment!.Token);
		Assert.Equal(1, _database.Context.Payments.Count());
	}

	[Fact]
	public async Task Request_StopsAtTheCodesLimit()
	{
		await PublishAsync(maxPayments: 1);

		Assert.Equal(
			CodeCheckoutStatus.Ready,
			(await _sut.RequestAsync("anna", "corso25", new())).Status
		);
		var refused = await _sut.RequestAsync("anna", "corso25", new());

		Assert.Equal(CodeCheckoutStatus.Unavailable, refused.Status);
		Assert.Equal(CodeAvailability.SoldOut, refused.Availability);
	}

	[Fact]
	public async Task Request_ThatIsMalformed_DoesNotUseUpALimitedCode()
	{
		await PublishAsync(maxPayments: 1);

		var invalid = await _sut.RequestAsync("anna", "corso25", new(PayerEmail: "not an email"));
		var tooMany = await _sut.RequestAsync("anna", "corso25", new(Quantity: 2));
		var valid = await _sut.RequestAsync("anna", "corso25", new());

		Assert.Equal(CodeCheckoutStatus.Invalid, invalid.Status);
		Assert.Equal(CodeCheckoutStatus.Invalid, tooMany.Status);
		Assert.Equal(CodeCheckoutStatus.Ready, valid.Status);
		Assert.Equal(1, _database.Context.Payments.Count());
	}

	[Fact]
	public async Task Request_ForAnUnknownCodeOrProfile_IsNotFound()
	{
		await PublishAsync();

		Assert.Equal(
			CodeCheckoutStatus.NotFound,
			(await _sut.RequestAsync("anna", "NOPE1", new())).Status
		);
		Assert.Equal(
			CodeCheckoutStatus.NotFound,
			(await _sut.RequestAsync("bruno", "CORSO25", new())).Status
		);
	}

	[Fact]
	public async Task Create_RefusesASecondCodeWithTheSameName()
	{
		await PublishAsync();

		var again = await _codes.TryCreateAsync(
			Anna,
			"CORSO25",
			new PaymentCodeTerms("Altro", 10m, "EUR")
		);

		Assert.False(again.IsValid);
	}
}
