namespace StoCash.Application.Tests;

/// <summary>Consents that end, and accounts the bank will not read.</summary>
public sealed partial class BankSyncRunnerTests
{
	[Fact]
	public async Task A_consent_the_bank_ended_disconnects_and_is_not_retried()
	{
		var connection = await ConnectAsync(await _fixture.AddOwnerAsync());
		_feed.Reads["uid-1"] = BankRead.Ended;

		var outcome = await Runner().RunOnceAsync();

		Assert.Equal(1, outcome.Ended);
		await using var context = _fixture.OtherContext();
		var stored = context.BankConnections.Single(candidate => candidate.Id == connection.Id);
		Assert.Equal(BankDisconnectReason.ConsentRevoked, stored.DisconnectReason);
		Assert.Empty(stored.ProtectedSession);

		_fixture.Time.Advance(TimeSpan.FromDays(1));
		await Runner().RunOnceAsync();
		Assert.Single(_feed.ReadsAsked);
	}

	[Fact]
	public async Task A_consent_past_its_date_disconnects_without_asking_the_bank()
	{
		await ConnectAsync(await _fixture.AddOwnerAsync());
		_fixture.Time.Advance(TimeSpan.FromDays(181));

		var outcome = await Runner().RunOnceAsync();

		Assert.Equal(1, outcome.Ended);
		Assert.Empty(_feed.ReadsAsked);
	}

	[Fact]
	public async Task One_account_failing_does_not_stop_the_others()
	{
		var owner = await _fixture.AddOwnerAsync();
		var payment = await _fixture.CreatePaymentAsync(owner, null);
		await ConnectAsync(owner, "uid-down");
		await ConnectAsync(owner, "uid-up");
		_feed.Failing.Add("uid-down");
		_feed.Reads["uid-up"] = new BankRead([Credit(payment.Token)], false);

		var outcome = await Runner().RunOnceAsync();

		Assert.Equal(1, outcome.Failed);
		Assert.Equal(PaymentStatus.Paid, (await ReloadAsync(payment)).Status);
	}

	[Fact]
	public async Task Without_an_application_nothing_is_read()
	{
		_feed.IsConfigured = false;

		Assert.False((await Runner().RunOnceAsync()).Configured);
	}
}
