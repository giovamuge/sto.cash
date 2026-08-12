namespace StoCash.Infrastructure.Tests;

public class ApiClientStoreTests
{
	private static readonly DateTimeOffset Now = new(2026, 3, 14, 15, 9, 26, TimeSpan.Zero);

	private static async Task<(ApiClientStore Store, Guid OwnerId)> SetUpAsync(
		SqliteAuthTestDatabase database
	)
	{
		var owner = User.Register("anna@example.com", "Anna", "hash", Now);
		await new UserStore(database.Connections).AddAsync(owner);
		return (new ApiClientStore(database.Connections), owner.Id);
	}

	[Fact]
	public async Task Round_trips_a_key_including_its_scope_list()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var (store, ownerId) = await SetUpAsync(database);

		var issued = ApiClient.Issue(
			ownerId,
			"Deploy script",
			["payments:read", "payments:write"],
			Now,
			Now.AddDays(90)
		);
		await store.AddAsync(issued.Client);

		var loaded = await store.FindBySecretHashAsync(issued.Client.SecretHash);

		Assert.NotNull(loaded);
		Assert.Equal("Deploy script", loaded.Name);
		Assert.Equal(issued.Client.KeyPreview, loaded.KeyPreview);
		Assert.Equal(["payments:read", "payments:write"], loaded.Scopes);
		Assert.Equal(Now.AddDays(90), loaded.ExpiresAt);
		Assert.Null(loaded.LastUsedAt);
		Assert.True(loaded.IsActive(Now));
	}

	[Fact]
	public async Task Round_trips_a_key_with_no_scopes()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var (store, ownerId) = await SetUpAsync(database);

		var issued = ApiClient.Issue(ownerId, "Unrestricted", null, Now);
		await store.AddAsync(issued.Client);

		var loaded = await store.FindBySecretHashAsync(issued.Client.SecretHash);

		Assert.NotNull(loaded);
		Assert.Empty(loaded.Scopes);
		Assert.True(loaded.HasScope("anything"));
		Assert.Null(loaded.ExpiresAt);
	}

	/// <summary>
	/// The presented secret is never what is looked up: only its digest is
	/// stored, so a database dump hands over no working key.
	/// </summary>
	[Fact]
	public async Task Finds_a_key_only_by_the_digest_of_its_secret()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var (store, ownerId) = await SetUpAsync(database);

		var issued = ApiClient.Issue(ownerId, "Deploy script", null, Now);
		await store.AddAsync(issued.Client);

		Assert.NotNull(await store.FindBySecretHashAsync(CredentialToken.Hash(issued.Secret)));
		Assert.Null(await store.FindBySecretHashAsync(issued.Secret));
	}

	[Fact]
	public async Task Update_persists_revocation_and_last_use()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var (store, ownerId) = await SetUpAsync(database);
		var issued = ApiClient.Issue(ownerId, "Deploy script", null, Now);
		await store.AddAsync(issued.Client);

		issued.Client.TouchLastUsed(Now.AddHours(1), TimeSpan.FromMinutes(5));
		issued.Client.Revoke(Now.AddHours(2));
		await store.UpdateAsync(issued.Client);

		var loaded = await store.FindBySecretHashAsync(issued.Client.SecretHash);

		Assert.NotNull(loaded);
		Assert.Equal(Now.AddHours(1), loaded.LastUsedAt);
		Assert.Equal(Now.AddHours(2), loaded.RevokedAt);
		Assert.False(loaded.IsActive(Now.AddHours(3)));
	}

	[Fact]
	public async Task Lists_only_the_keys_belonging_to_one_owner()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var (store, ownerId) = await SetUpAsync(database);

		var other = User.Register("bob@example.com", "Bob", "hash", Now);
		await new UserStore(database.Connections).AddAsync(other);

		await store.AddAsync(ApiClient.Issue(ownerId, "Mine", null, Now).Client);
		await store.AddAsync(ApiClient.Issue(other.Id, "Theirs", null, Now).Client);

		var mine = await store.ListByOwnerAsync(ownerId);

		Assert.Equal("Mine", Assert.Single(mine).Name);
	}
}
