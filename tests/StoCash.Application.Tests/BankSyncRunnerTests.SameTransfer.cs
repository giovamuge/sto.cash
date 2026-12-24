namespace StoCash.Application.Tests;

/// <summary>
/// One transfer is one payment, whoever tells of it: the bank's credit for a
/// transfer an email already settled must not settle a second request.
/// </summary>
public sealed partial class BankSyncRunnerTests
{
	private const string PayerIban = "IT02L1234512345123456789012";

	private void Reads(params BankCredit[] credits) =>
		_feed.Reads["uid-1"] = new BankRead(credits, false);

	private Task SettleByEmailAsync(Payment payment, Guid owner) =>
		_fixture.Service.ReconcileAsync(_fixture.NotificationFor(payment), owner);

	[Fact]
	public async Task The_credit_of_an_emailed_transfer_confirms_it_and_settles_nothing_else()
	{
		var owner = await _fixture.AddOwnerAsync();
		var emailed = await _fixture.CreatePaymentAsync(owner, null);
		await SettleByEmailAsync(emailed, owner);
		var waiting = await _fixture.CreatePaymentAsync(owner, null);
		await ConnectAsync(owner);
		Reads(Credit("quota"));

		var outcome = await Runner().RunOnceAsync();

		Assert.Equal(0, outcome.Settled);
		Assert.Equal(PaymentStatus.Pending, (await ReloadAsync(waiting)).Status);
		Assert.Equal(SettlementEvidence.Bank, (await ReloadAsync(emailed)).Evidence);
	}

	[Fact]
	public async Task A_second_credit_of_the_same_amount_settles_the_request_still_waiting()
	{
		var owner = await _fixture.AddOwnerAsync();
		await SettleByEmailAsync(await _fixture.CreatePaymentAsync(owner, null), owner);
		var waiting = await _fixture.CreatePaymentAsync(owner, null);
		await ConnectAsync(owner);
		Reads(Credit("quota"), Credit("quota") with { TransactionId = "E2" });

		var outcome = await Runner().RunOnceAsync();

		Assert.Equal(1, outcome.Settled);
		Assert.Equal(PaymentStatus.Paid, (await ReloadAsync(waiting)).Status);
	}

	[Fact]
	public async Task A_transfer_that_may_be_one_marked_paid_by_hand_is_left_to_the_owner()
	{
		var owner = await _fixture.AddOwnerAsync();
		var marked = await _fixture.CreatePaymentAsync(owner, null);
		await _fixture.Payments.MarkPaidAsync(owner, marked.Id);
		var waiting = await _fixture.CreatePaymentAsync(owner, null);
		await ConnectAsync(owner);
		Reads(Credit("quota"));

		await Runner().RunOnceAsync();

		Assert.Equal(PaymentStatus.NeedsReview, (await ReloadAsync(waiting)).Status);
		Assert.Equal(SettlementEvidence.Manual, (await ReloadAsync(marked)).Evidence);
	}

	[Fact]
	public async Task A_credit_from_the_waiting_requests_own_payer_settles_that_one()
	{
		var owner = await _fixture.AddOwnerAsync();
		await SettleByEmailAsync(await _fixture.CreatePaymentAsync(owner, null), owner);
		var waiting = await _fixture.Payments.CreateAsync(owner, 42.50m, "EUR", PayerIban);
		await ConnectAsync(owner);
		Reads(Credit("quota", iban: PayerIban));

		await Runner().RunOnceAsync();

		Assert.Equal(PaymentStatus.Paid, (await ReloadAsync(waiting)).Status);
	}

	[Fact]
	public async Task A_credit_booked_before_the_request_existed_cannot_pay_it()
	{
		var owner = await _fixture.AddOwnerAsync();
		var old = Credit("quota");
		_fixture.Time.Advance(TimeSpan.FromDays(2));
		var payment = await _fixture.CreatePaymentAsync(owner, null);
		await ConnectAsync(owner);
		Reads(old);

		await Runner().RunOnceAsync();

		Assert.Equal(PaymentStatus.Pending, (await ReloadAsync(payment)).Status);
	}

	[Fact]
	public async Task A_credit_settles_the_request_an_email_left_for_review()
	{
		var owner = await _fixture.AddOwnerAsync();
		var payment = await _fixture.CreatePaymentAsync(owner, null);
		payment.FlagForReview(_fixture.Time.GetUtcNow());
		await _fixture.Context.SaveChangesAsync();
		await ConnectAsync(owner);
		Reads(Credit("quota"));

		await Runner().RunOnceAsync();

		Assert.Equal(PaymentStatus.Paid, (await ReloadAsync(payment)).Status);
	}
}
