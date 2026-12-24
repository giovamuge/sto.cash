using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

/// <summary>
/// Reading connected accounts: a credit settles through the same
/// reconciliation as an email, with Bank as the evidence; a consent that ends
/// disconnects instead of being retried; one account failing stops no other.
/// </summary>
public sealed partial class BankSyncRunnerTests : IAsyncLifetime
{
	private CallbackFixture _fixture = null!;
	private readonly FakeBankFeed _feed = new();

	public async Task InitializeAsync() => _fixture = await CallbackFixture.CreateAsync();

	public async Task DisposeAsync() => await _fixture.DisposeAsync();

	private BankSyncRunner Runner() =>
		new(
			_fixture.Context,
			_feed,
			_fixture.Service,
			_fixture.Delivery,
			_fixture.Time,
			Options.Create(new BankingOptions()),
			NullLogger<BankSyncRunner>.Instance
		);

	private async Task<BankConnection> ConnectAsync(Guid owner, string uid = "uid-1")
	{
		var connection = BankConnection.Connect(
			owner,
			Guid.NewGuid(),
			"Intesa Sanpaolo",
			"IT",
			uid,
			"IT60X0542811101000000123456",
			"Conto",
			"EUR",
			TestBanks.Protector.Protect("session-1"),
			_fixture.Time.GetUtcNow(),
			_fixture.Time.GetUtcNow().AddDays(180)
		);
		_fixture.Context.BankConnections.Add(connection);
		await _fixture.Context.SaveChangesAsync();
		return connection;
	}

	private BankCredit Credit(string? reference, decimal amount = 42.50m, string? iban = null) =>
		new(
			DateOnly.FromDateTime(_fixture.Time.GetUtcNow().UtcDateTime),
			amount,
			"EUR",
			"Marco Bianchi",
			iban,
			reference,
			"E1"
		);

	private async Task<Payment> ReloadAsync(Payment payment)
	{
		await using var context = _fixture.OtherContext();
		return context.Payments.Single(candidate => candidate.Id == payment.Id);
	}

	[Fact]
	public async Task A_credit_naming_a_token_settles_it_with_the_bank_as_evidence()
	{
		var owner = await _fixture.AddOwnerAsync();
		var payment = await _fixture.CreatePaymentAsync(owner, null);
		await ConnectAsync(owner);
		_feed.Reads["uid-1"] = new BankRead([Credit($"cena {payment.Token}")], false);

		var outcome = await Runner().RunOnceAsync();

		Assert.Equal(1, outcome.Settled);
		var settled = await ReloadAsync(payment);
		Assert.Equal(PaymentStatus.Paid, settled.Status);
		Assert.Equal(SettlementEvidence.Bank, settled.Evidence);
	}

	[Fact]
	public async Task A_credit_without_a_token_settles_by_the_payers_iban_and_amount()
	{
		var owner = await _fixture.AddOwnerAsync();
		var payment = await _fixture.Payments.CreateAsync(
			owner,
			42.50m,
			"EUR",
			"IT02L1234512345123456789012"
		);
		await ConnectAsync(owner);
		_feed.Reads["uid-1"] = new BankRead(
			[Credit("affitto", iban: "IT02L1234512345123456789012")],
			false
		);

		await Runner().RunOnceAsync();

		Assert.Equal(PaymentStatus.Paid, (await ReloadAsync(payment)).Status);
	}

	[Fact]
	public async Task Another_owners_credit_never_settles_this_owners_payment()
	{
		var owner = await _fixture.AddOwnerAsync();
		var payment = await _fixture.CreatePaymentAsync(owner, null);
		await ConnectAsync(await _fixture.AddOwnerAsync());
		_feed.Reads["uid-1"] = new BankRead([Credit(payment.Token)], false);

		await Runner().RunOnceAsync();

		Assert.Equal(PaymentStatus.Pending, (await ReloadAsync(payment)).Status);
	}

	[Fact]
	public async Task An_account_read_recently_is_not_read_again()
	{
		var owner = await _fixture.AddOwnerAsync();
		await ConnectAsync(owner);
		await Runner().RunOnceAsync();
		_fixture.Time.Advance(TimeSpan.FromHours(5));

		await Runner().RunOnceAsync();
		Assert.Single(_feed.ReadsAsked);

		_fixture.Time.Advance(TimeSpan.FromHours(1));
		await Runner().RunOnceAsync();
		Assert.Equal(2, _feed.ReadsAsked.Count);
	}
}
