namespace StoCash.Infrastructure.Tests;

public class UserStoreTests
{
	private static readonly DateTimeOffset Now = new(2026, 3, 14, 15, 9, 26, TimeSpan.Zero);

	/// <summary>
	/// The timestamp and id formats are pinned by hand rather than left to the
	/// provider, so a full round-trip is the test that matters most: it is the
	/// only thing standing between a format change and silent corruption.
	/// </summary>
	[Fact]
	public async Task Round_trips_every_field_of_a_registered_user()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var store = new UserStore(database.Connections);

		var user = User.Register("anna@example.com", "Anna", "v1.210000.c2FsdA==.aGFzaA==", Now);
		user.TryVerifyEmail("anna@example.com", Now.AddMinutes(5));
		user.SetDefaultCallbackUrl("https://example.com/paid");
		var secret = user.RotateWebhookSecret(Now.AddMinutes(10));
		await store.AddAsync(user);

		var loaded = await store.FindByIdAsync(user.Id);

		Assert.NotNull(loaded);
		Assert.Equal(user.Id, loaded.Id);
		Assert.Equal("anna@example.com", loaded.Email);
		Assert.Equal("Anna", loaded.DisplayName);
		Assert.Equal(user.PasswordHash, loaded.PasswordHash);
		Assert.Equal(Now, loaded.CreatedAt);
		Assert.Equal(Now, loaded.RegisteredAt);
		Assert.Equal(Now.AddMinutes(5), loaded.EmailVerifiedAt);
		Assert.Equal("https://example.com/paid", loaded.DefaultCallbackUrl);

		// Stored in clear, unlike every other credential here: signing needs
		// the key back, and a digest cannot produce an HMAC.
		Assert.Equal(secret, loaded.WebhookSecret);
		Assert.Equal(Now.AddMinutes(10), loaded.WebhookSecretIssuedAt);
	}

	[Fact]
	public async Task Round_trips_a_guest_with_every_optional_column_null()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var store = new UserStore(database.Connections);

		var guest = User.Guest("guest@example.com", Now);
		await store.AddAsync(guest);

		var loaded = await store.FindByIdAsync(guest.Id);

		Assert.NotNull(loaded);
		Assert.True(loaded.IsGuest);
		Assert.Null(loaded.DisplayName);
		Assert.Null(loaded.PasswordHash);
		Assert.Null(loaded.RegisteredAt);
		Assert.Null(loaded.EmailVerifiedAt);
	}

	/// <summary>
	/// Offsets are normalized to UTC on the way in, so a non-UTC input must
	/// come back as the same instant rather than the same wall clock.
	/// </summary>
	[Fact]
	public async Task Stores_a_non_utc_timestamp_as_the_same_instant()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var store = new UserStore(database.Connections);
		var romeTime = new DateTimeOffset(2026, 6, 1, 14, 30, 0, TimeSpan.FromHours(2));

		var user = User.Register("anna@example.com", "Anna", "hash", romeTime);
		await store.AddAsync(user);

		var loaded = await store.FindByIdAsync(user.Id);

		Assert.NotNull(loaded);
		Assert.Equal(romeTime.ToUniversalTime(), loaded.CreatedAt);
		Assert.Equal(romeTime, loaded.CreatedAt);
	}

	[Fact]
	public async Task Finds_a_user_by_email_however_it_was_typed()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var store = new UserStore(database.Connections);
		await store.AddAsync(User.Register("anna@example.com", "Anna", "hash", Now));

		var loaded = await store.FindByEmailAsync("  Anna@Example.COM  ");

		Assert.NotNull(loaded);
		Assert.Equal("anna@example.com", loaded.Email);
	}

	[Fact]
	public async Task Returns_null_for_an_unknown_user()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var store = new UserStore(database.Connections);

		Assert.Null(await store.FindByIdAsync(Guid.NewGuid()));
		Assert.Null(await store.FindByEmailAsync("nobody@example.com"));
	}

	[Fact]
	public async Task Update_persists_a_promotion_from_guest_to_registered()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var store = new UserStore(database.Connections);
		var guest = User.Guest("anna@example.com", Now);
		await store.AddAsync(guest);

		guest.TryPromoteToRegistered("Anna", "hash", Now.AddDays(1));
		await store.UpdateAsync(guest);

		var loaded = await store.FindByIdAsync(guest.Id);

		Assert.NotNull(loaded);
		Assert.False(loaded.IsGuest);
		Assert.Equal("Anna", loaded.DisplayName);
		Assert.Equal(Now.AddDays(1), loaded.RegisteredAt);
	}

	/// <summary>One address is one account — enforced by the database, not by hope.</summary>
	[Fact]
	public async Task Refuses_a_second_account_for_the_same_address()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var store = new UserStore(database.Connections);
		await store.AddAsync(User.Register("anna@example.com", "Anna", "hash", Now));

		await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
			store.AddAsync(User.Guest("anna@example.com", Now))
		);
	}
}
