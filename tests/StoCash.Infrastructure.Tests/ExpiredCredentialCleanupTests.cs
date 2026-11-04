namespace StoCash.Infrastructure.Tests;

/// <summary>
/// Sessions and verification links that ran out are removed in the database,
/// in one statement each, and nothing else is: a row still usable at the
/// moment of the sweep survives it.
/// </summary>
public sealed class ExpiredCredentialCleanupTests
{
	private static readonly DateTimeOffset Now = new(2026, 3, 14, 15, 9, 26, TimeSpan.Zero);
	private static readonly TimeSpan Idle = TimeSpan.FromDays(7);
	private static readonly TimeSpan Absolute = TimeSpan.FromDays(30);
	private static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

	[Fact]
	public async Task Sessions_past_their_deadline_go_and_live_ones_stay()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var userId = await AddUserAsync(database);
		var store = new UserSessionStore(database.Connections);
		var expired = UserSession.Issue(userId, Now.AddDays(-10), Idle, Absolute);
		var live = UserSession.Issue(userId, Now.AddDays(-1), Idle, Absolute);
		await store.AddAsync(expired.Session);
		await store.AddAsync(live.Session);

		var removed = await store.DeleteExpiredAsync(Now);

		Assert.Equal(1, removed);
		Assert.Null(await store.FindByTokenHashAsync(expired.Session.TokenHash));
		Assert.NotNull(await store.FindByTokenHashAsync(live.Session.TokenHash));
	}

	[Fact]
	public async Task A_session_is_dead_from_its_deadline_on_so_the_sweep_takes_it_then()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var userId = await AddUserAsync(database);
		var store = new UserSessionStore(database.Connections);
		var issued = UserSession.Issue(userId, Now - Idle, Idle, Absolute);
		await store.AddAsync(issued.Session);

		// IsActive is "now < ExpiresAt": at ExpiresAt itself the session is over.
		Assert.False(issued.Session.IsActive(Now));
		Assert.Equal(1, await store.DeleteExpiredAsync(Now));
	}

	[Fact]
	public async Task Verification_links_past_their_deadline_go_and_live_ones_stay()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var userId = await AddUserAsync(database);
		var store = new EmailVerificationTokenStore(database.Connections);
		var expired = EmailVerificationToken.Issue(
			userId,
			"a@example.com",
			Now.AddDays(-3),
			Lifetime
		);
		var live = EmailVerificationToken.Issue(
			userId,
			"a@example.com",
			Now.AddHours(-1),
			Lifetime
		);
		await store.AddAsync(expired.Verification);
		await store.AddAsync(live.Verification);

		var removed = await store.DeleteExpiredAsync(Now);

		Assert.Equal(1, removed);
		Assert.Null(await store.FindByTokenHashAsync(expired.Verification.TokenHash));
		Assert.NotNull(await store.FindByTokenHashAsync(live.Verification.TokenHash));
	}

	private static async Task<Guid> AddUserAsync(SqliteAuthTestDatabase database)
	{
		var user = User.Register("anna@example.com", "Anna", "hash", Now);
		await new UserStore(database.Connections).AddAsync(user);
		return user.Id;
	}
}
