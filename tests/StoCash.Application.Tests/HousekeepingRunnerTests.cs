using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StoCash.Application.Housekeeping;

namespace StoCash.Application.Tests;

/// <summary>
/// The run that tidies what would otherwise grow for ever: requests nobody
/// paid in time, and the sessions, sign-in attempts and verification links
/// that ran out. Each is one statement, and a run reports what it removed.
/// </summary>
public sealed class HousekeepingRunnerTests : IAsyncLifetime
{
	private static readonly DateTimeOffset Now = new(2026, 3, 14, 15, 9, 26, TimeSpan.Zero);

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _time = new(Now);
	private SqliteAuthTestDatabase _auth = null!;

	public async Task InitializeAsync() => _auth = await SqliteAuthTestDatabase.CreateAsync();

	[Fact]
	public async Task A_run_removes_what_ran_out_and_reports_how_much()
	{
		await SeedAsync();

		var outcome = await Runner().RunOnceAsync();

		Assert.Equal(new HousekeepingOutcome(1, 1, 1, 1, 1), outcome);
	}

	[Fact]
	public async Task A_second_run_finds_nothing_left_to_do()
	{
		await SeedAsync();
		await Runner().RunOnceAsync();

		var outcome = await Runner().RunOnceAsync();

		Assert.Equal(new HousekeepingOutcome(0, 0, 0, 0, 0), outcome);
	}

	private async Task SeedAsync()
	{
		var owner = User.Register("anna@example.com", "Anna", "hash", Now.AddDays(-60));
		await new UserStore(_auth.Connections).AddAsync(owner);

		await new UserSessionStore(_auth.Connections).AddAsync(
			UserSession
				.Issue(owner.Id, Now.AddDays(-20), TimeSpan.FromDays(7), TimeSpan.FromDays(30))
				.Session
		);
		await new UserSessionStore(_auth.Connections).AddAsync(
			UserSession
				.Issue(owner.Id, Now.AddDays(-1), TimeSpan.FromDays(7), TimeSpan.FromDays(30))
				.Session
		);

		await new OAuthAuthorizationStateStore(_auth.Connections).AddAsync(
			OAuthAuthorizationState
				.Issue(AuthProvider.Google, null, Now.AddHours(-2), TimeSpan.FromMinutes(10))
				.State
		);
		await new OAuthAuthorizationStateStore(_auth.Connections).AddAsync(
			OAuthAuthorizationState
				.Issue(AuthProvider.Google, null, Now, TimeSpan.FromMinutes(10))
				.State
		);

		await new EmailVerificationTokenStore(_auth.Connections).AddAsync(
			EmailVerificationToken
				.Issue(owner.Id, "anna@example.com", Now.AddDays(-3), TimeSpan.FromHours(24))
				.Verification
		);
		await new EmailVerificationTokenStore(_auth.Connections).AddAsync(
			EmailVerificationToken
				.Issue(owner.Id, "anna@example.com", Now, TimeSpan.FromHours(24))
				.Verification
		);

		await new PasswordResetTokenStore(_auth.Connections).AddAsync(
			PasswordResetToken.Issue(owner.Id, Now.AddHours(-3), TimeSpan.FromHours(1)).Reset
		);
		await new PasswordResetTokenStore(_auth.Connections).AddAsync(
			PasswordResetToken.Issue(owner.Id, Now, TimeSpan.FromHours(1)).Reset
		);

		_database.Context.Payments.Add(
			Payment.Create(
				owner.Id,
				10m,
				"EUR",
				"PAYOVERDUE1",
				Now.AddDays(-9),
				TimeSpan.FromDays(1)
			)
		);
		_database.Context.Payments.Add(
			Payment.Create(owner.Id, 10m, "EUR", "PAYOPEN0001", Now, TimeSpan.FromDays(1))
		);
		await _database.Context.SaveChangesAsync();
	}

	private HousekeepingRunner Runner() =>
		new(
			new PaymentService(_database.Context, _time, Options.Create(new PaymentOptions())),
			new UserSessionStore(_auth.Connections),
			new OAuthAuthorizationStateStore(_auth.Connections),
			new AppSignInHandoffStore(_auth.Connections),
			TestBanks.Service(_database.Context, _time, new FakeBankFeed()),
			new EmailVerificationTokenStore(_auth.Connections),
			new PasswordResetTokenStore(_auth.Connections),
			_time,
			NullLogger<HousekeepingRunner>.Instance
		);

	public async Task DisposeAsync()
	{
		_database.Dispose();
		await _auth.DisposeAsync();
	}
}
