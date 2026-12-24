namespace StoCash.Application.Tests;

/// <summary>Reads overlap on purpose; a credit is offered to reconciliation once.</summary>
public sealed partial class BankSyncRunnerTests
{
	/// <summary>
	/// Each read starts days before the last, so a credit comes back. Offered
	/// again, a tokenless one would settle a newer request from the same payer.
	/// </summary>
	[Fact]
	public async Task A_credit_read_again_is_not_offered_again()
	{
		var owner = await _fixture.AddOwnerAsync();
		var first = await _fixture.Payments.CreateAsync(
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
		_fixture.Time.Advance(TimeSpan.FromHours(7));
		var second = await _fixture.Payments.CreateAsync(
			owner,
			42.50m,
			"EUR",
			"IT02L1234512345123456789012"
		);

		var outcome = await Runner().RunOnceAsync();

		Assert.Equal(0, outcome.Credits);
		Assert.Equal(PaymentStatus.Paid, (await ReloadAsync(first)).Status);
		Assert.Equal(PaymentStatus.Pending, (await ReloadAsync(second)).Status);
	}

	[Fact]
	public async Task Two_identical_credits_in_one_read_are_two_credits()
	{
		var owner = await _fixture.AddOwnerAsync();
		await ConnectAsync(owner);
		var credit = Credit("quota") with { TransactionId = null };
		_feed.Reads["uid-1"] = new BankRead([credit, credit], false);

		Assert.Equal(2, (await Runner().RunOnceAsync()).Credits);
	}

	[Fact]
	public async Task Digests_go_once_their_day_leaves_the_window()
	{
		var owner = await _fixture.AddOwnerAsync();
		await ConnectAsync(owner);
		_feed.Reads["uid-1"] = new BankRead([Credit("quota")], false);
		await Runner().RunOnceAsync();
		_feed.Reads["uid-1"] = new BankRead([], false);
		_fixture.Time.Advance(TimeSpan.FromDays(6));
		await Runner().RunOnceAsync();
		Assert.Single(_fixture.OtherContext().BankCreditsSeen);

		// The next read starts five days before the last: after the credit's day.
		_fixture.Time.Advance(TimeSpan.FromHours(6));
		await Runner().RunOnceAsync();

		await using var context = _fixture.OtherContext();
		Assert.Empty(context.BankCreditsSeen);
	}

	/// <summary>The renewed account is a new connection; what the old one read still counts.</summary>
	[Fact]
	public async Task A_credit_read_under_the_old_consent_is_not_offered_under_the_new_one()
	{
		var owner = await _fixture.AddOwnerAsync();
		var old = await ConnectAsync(owner);
		Reads(Credit("quota"));
		await Runner().RunOnceAsync();
		old = _fixture.Context.BankConnections.Single(candidate => candidate.Id == old.Id);
		old.Disconnect(_fixture.Time.GetUtcNow(), BankDisconnectReason.ConsentExpired);
		await ConnectAsync(owner, "uid-2");
		_feed.Reads["uid-2"] = _feed.Reads["uid-1"];

		Assert.Equal(0, (await Runner().RunOnceAsync()).Credits);
	}

	/// <summary>Its digest would go at once, and it would be offered on every read.</summary>
	[Fact]
	public async Task A_credit_booked_before_the_day_asked_for_is_left_out()
	{
		await ConnectAsync(await _fixture.AddOwnerAsync());
		var credit = Credit("quota");
		Reads(credit with { BookingDate = credit.BookingDate.AddDays(-6) });

		Assert.Equal(0, (await Runner().RunOnceAsync()).Credits);
	}
}
