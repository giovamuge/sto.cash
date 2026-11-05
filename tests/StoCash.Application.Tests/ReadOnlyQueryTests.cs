using StoCash.Application.Mailboxes;
using StoCash.Application.Payouts;
using StoCash.Application.Profiles;
using StoCash.Domain.Profiles;

namespace StoCash.Application.Tests;

/// <summary>
/// The reads a payer or a visitor causes track nothing: they change nothing, so
/// there is nothing for the change tracker to watch, and a long-lived context
/// would only be made heavier by them.
/// </summary>
public sealed class ReadOnlyQueryTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();
	private static readonly DateTimeOffset Now = new(2026, 9, 1, 12, 0, 0, TimeSpan.Zero);

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _time = new(Now);

	[Fact]
	public async Task Resolving_the_account_a_payer_is_shown_tracks_nothing()
	{
		var accounts = new PayoutAccountService(
			_database.Context,
			_time,
			new MailboxRemovalService(_database.Context)
		);
		var named = await accounts.CreateAsync(
			Owner,
			"Main",
			new PayoutDetails(PayPalHandle: "anna")
		);
		await accounts.CreateAsync(Owner, "Other", new PayoutDetails(PayPalHandle: "other"));
		_database.Context.ChangeTracker.Clear();

		Assert.NotNull(await accounts.ResolveForPaymentAsync(Owner, named.Id));
		Assert.NotNull(await accounts.ResolveForPaymentAsync(Owner, null));

		Assert.Empty(_database.Context.ChangeTracker.Entries());
	}

	[Fact]
	public async Task Reading_a_public_profile_and_its_photo_tracks_nothing()
	{
		var accounts = new PayoutAccountService(
			_database.Context,
			_time,
			new MailboxRemovalService(_database.Context)
		);
		var account = await accounts.CreateAsync(
			Owner,
			"PayPal",
			new PayoutDetails(PayPalHandle: "anna")
		);
		var profiles = new PayeeProfileService(_database.Context, _time);
		await profiles.SaveAsync(Owner, new ProfileDraft("anna", "Anna", null, [account.Id], true));
		_database.Context.ChangeTracker.Clear();

		var lookup = await profiles.FindPublicAsync("anna", null);
		await profiles.GetPublicAvatarAsync("anna", null);

		Assert.Equal(PublicProfileStatus.Open, lookup.Status);
		Assert.Empty(_database.Context.ChangeTracker.Entries());
	}

	[Fact]
	public async Task A_failed_passcode_attempt_is_still_saved_so_the_lockout_can_engage()
	{
		var accounts = new PayoutAccountService(
			_database.Context,
			_time,
			new MailboxRemovalService(_database.Context)
		);
		var account = await accounts.CreateAsync(
			Owner,
			"PayPal",
			new PayoutDetails(PayPalHandle: "anna")
		);
		var profiles = new PayeeProfileService(_database.Context, _time);
		await profiles.SaveAsync(Owner, new ProfileDraft("anna", "Anna", null, [account.Id], true));
		await profiles.SetPasscodeAsync(Owner, "482915");
		_database.Context.ChangeTracker.Clear();

		var wrong = await profiles.UnlockAsync("anna", "000000");

		Assert.NotEqual(PasscodeCheck.Accepted, wrong.Check);
		var stored = Assert.Single(_database.Context.PayeeProfiles);
		Assert.Equal(1, stored.FailedAttempts);
	}

	public void Dispose() => _database.Dispose();
}
