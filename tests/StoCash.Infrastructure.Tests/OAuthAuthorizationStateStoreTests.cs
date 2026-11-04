namespace StoCash.Infrastructure.Tests;

public class OAuthAuthorizationStateStoreTests
{
	private static readonly DateTimeOffset Now = new(2026, 3, 14, 15, 9, 26, TimeSpan.Zero);
	private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

	private static IssuedAuthorizationState Issue() =>
		OAuthAuthorizationState.Issue(AuthProvider.Google, "/payments", Now, Lifetime);

	[Fact]
	public async Task Round_trips_an_in_flight_sign_in()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var store = new OAuthAuthorizationStateStore(database.Connections);

		var issued = Issue();
		await store.AddAsync(issued.State);

		var loaded = await store.FindByStateHashAsync(CredentialToken.Hash(issued.StateToken));

		Assert.NotNull(loaded);
		Assert.Equal(AuthProvider.Google, loaded.Provider);
		Assert.Equal(issued.State.CodeVerifier, loaded.CodeVerifier);
		Assert.Equal("/payments", loaded.ReturnUrl);
		Assert.Equal(Now + Lifetime, loaded.ExpiresAt);
		Assert.True(loaded.IsRedeemable(Now));
	}

	[Fact]
	public async Task Round_trips_an_attempt_with_no_return_url()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var store = new OAuthAuthorizationStateStore(database.Connections);

		var issued = OAuthAuthorizationState.Issue(AuthProvider.GitHub, null, Now, Lifetime);
		await store.AddAsync(issued.State);

		var loaded = await store.FindByStateHashAsync(issued.State.StateHash);

		Assert.NotNull(loaded);
		Assert.Null(loaded.ReturnUrl);
		Assert.Equal(AuthProvider.GitHub, loaded.Provider);
	}

	[Fact]
	public async Task Finds_an_attempt_only_by_the_digest_of_its_state()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var store = new OAuthAuthorizationStateStore(database.Connections);
		var issued = Issue();
		await store.AddAsync(issued.State);

		Assert.Null(await store.FindByStateHashAsync(issued.StateToken));
	}

	[Fact]
	public async Task Update_persists_that_the_attempt_was_spent()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var store = new OAuthAuthorizationStateStore(database.Connections);
		var issued = Issue();
		await store.AddAsync(issued.State);

		issued.State.TryConsume(Now.AddMinutes(1));
		Assert.True(await store.ConsumeAsync(issued.State));

		var loaded = await store.FindByStateHashAsync(issued.State.StateHash);

		Assert.NotNull(loaded);
		Assert.False(loaded.IsRedeemable(Now.AddMinutes(2)));
	}

	/// <summary>
	/// Two callbacks with the same state, read before either spent it: both
	/// consume it in memory, and only the first may go on to the exchange.
	/// </summary>
	[Fact]
	public async Task Of_two_concurrent_redemptions_only_the_first_spends_the_state()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var store = new OAuthAuthorizationStateStore(database.Connections);
		var issued = Issue();
		await store.AddAsync(issued.State);

		var first = await store.FindByStateHashAsync(issued.State.StateHash);
		var second = await store.FindByStateHashAsync(issued.State.StateHash);
		Assert.True(first!.TryConsume(Now.AddMinutes(1)));
		Assert.True(second!.TryConsume(Now.AddMinutes(1)));

		Assert.True(await store.ConsumeAsync(first));
		Assert.False(await store.ConsumeAsync(second));
	}

	/// <summary>
	/// Most sign-ins are abandoned, so the rows they leave behind have to be
	/// collectable — and only the expired ones.
	/// </summary>
	[Fact]
	public async Task Sweeping_removes_expired_attempts_and_leaves_live_ones()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var store = new OAuthAuthorizationStateStore(database.Connections);

		var stale = Issue();
		var live = OAuthAuthorizationState.Issue(
			AuthProvider.Google,
			null,
			Now.AddMinutes(9),
			Lifetime
		);
		await store.AddAsync(stale.State);
		await store.AddAsync(live.State);

		var removed = await store.DeleteExpiredAsync(Now + Lifetime);

		Assert.Equal(1, removed);
		Assert.Null(await store.FindByStateHashAsync(stale.State.StateHash));
		Assert.NotNull(await store.FindByStateHashAsync(live.State.StateHash));
	}
}
