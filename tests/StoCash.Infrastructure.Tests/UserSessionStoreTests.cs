namespace StoCash.Infrastructure.Tests;

public class UserSessionStoreTests
{
	private static readonly DateTimeOffset Now = new(2026, 3, 14, 15, 9, 26, TimeSpan.Zero);
	private static readonly TimeSpan Idle = TimeSpan.FromDays(7);
	private static readonly TimeSpan Absolute = TimeSpan.FromDays(30);

	private static async Task<(UserSessionStore Store, Guid UserId)> SetUpAsync(
		SqliteAuthTestDatabase database
	)
	{
		var user = User.Register("anna@example.com", "Anna", "hash", Now);
		await new UserStore(database.Connections).AddAsync(user);
		return (new UserSessionStore(database.Connections), user.Id);
	}

	[Fact]
	public async Task Round_trips_every_field_of_a_session()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var (store, userId) = await SetUpAsync(database);

		var issued = UserSession.Issue(userId, Now, Idle, Absolute);
		await store.AddAsync(issued.Session);

		var loaded = await store.FindByTokenHashAsync(issued.Session.TokenHash);

		Assert.NotNull(loaded);
		Assert.Equal(issued.Session.Id, loaded.Id);
		Assert.Equal(userId, loaded.UserId);
		Assert.Equal(Now, loaded.CreatedAt);
		Assert.Equal(Now + Idle, loaded.ExpiresAt);
		Assert.Equal(Now + Absolute, loaded.AbsoluteExpiresAt);
		Assert.Equal(Now, loaded.LastSeenAt);
		Assert.Null(loaded.RevokedAt);
		Assert.True(loaded.IsActive(Now));
	}

	[Fact]
	public async Task Finds_a_session_only_by_the_digest_of_its_token()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var (store, userId) = await SetUpAsync(database);

		var issued = UserSession.Issue(userId, Now, Idle, Absolute);
		await store.AddAsync(issued.Session);

		Assert.NotNull(await store.FindByTokenHashAsync(CredentialToken.Hash(issued.Token)));
		Assert.Null(await store.FindByTokenHashAsync(issued.Token));
	}

	[Fact]
	public async Task Update_persists_a_slid_deadline()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var (store, userId) = await SetUpAsync(database);
		var issued = UserSession.Issue(userId, Now, Idle, Absolute);
		await store.AddAsync(issued.Session);

		var later = Now.AddDays(3);
		issued.Session.Slide(later, Idle, TimeSpan.Zero);
		await store.UpdateAsync(issued.Session);

		var loaded = await store.FindByTokenHashAsync(issued.Session.TokenHash);

		Assert.NotNull(loaded);
		Assert.Equal(later + Idle, loaded.ExpiresAt);
		Assert.Equal(later, loaded.LastSeenAt);
	}

	/// <summary>
	/// What a password change and "sign out everywhere" both need.
	/// </summary>
	[Fact]
	public async Task Revoking_all_ends_every_live_session_the_user_holds()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var (store, userId) = await SetUpAsync(database);

		var first = UserSession.Issue(userId, Now, Idle, Absolute);
		var second = UserSession.Issue(userId, Now, Idle, Absolute);
		await store.AddAsync(first.Session);
		await store.AddAsync(second.Session);

		var revoked = await store.RevokeAllForUserAsync(userId, Now.AddHours(1));

		Assert.Equal(2, revoked);
		var loaded = await store.FindByTokenHashAsync(first.Session.TokenHash);
		Assert.NotNull(loaded);
		Assert.False(loaded.IsActive(Now.AddHours(2)));
	}

	[Fact]
	public async Task Revoking_all_skips_sessions_already_revoked()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var (store, userId) = await SetUpAsync(database);
		var issued = UserSession.Issue(userId, Now, Idle, Absolute);
		issued.Session.Revoke(Now);
		await store.AddAsync(issued.Session);

		Assert.Equal(0, await store.RevokeAllForUserAsync(userId, Now.AddHours(1)));
	}

	/// <summary>
	/// Deleting an account must not leave its sessions usable, which only
	/// holds if SQLite is actually enforcing foreign keys.
	/// </summary>
	[Fact]
	public async Task A_session_cannot_outlive_the_user_it_belongs_to()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var (store, _) = await SetUpAsync(database);

		await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
			store.AddAsync(UserSession.Issue(Guid.NewGuid(), Now, Idle, Absolute).Session)
		);
	}
}
