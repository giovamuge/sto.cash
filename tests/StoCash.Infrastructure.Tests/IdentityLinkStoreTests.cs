namespace StoCash.Infrastructure.Tests;

/// <summary>
/// The two stores that hang off a user account: external provider links and
/// outstanding email verification links.
/// </summary>
public class IdentityLinkStoreTests
{
	private static readonly DateTimeOffset Now = new(2026, 3, 14, 15, 9, 26, TimeSpan.Zero);
	private static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

	private static async Task<Guid> AddUserAsync(SqliteAuthTestDatabase database)
	{
		var user = User.Register("anna@example.com", "Anna", "hash", Now);
		await new UserStore(database.Connections).AddAsync(user);
		return user.Id;
	}

	private static ExternalIdentity GoogleIdentity(string subject = "google-subject-1") =>
		new(AuthProvider.Google, subject, "anna@example.com", true, "Anna");

	[Fact]
	public async Task Round_trips_an_external_login()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var userId = await AddUserAsync(database);
		var store = new ExternalLoginStore(database.Connections);

		await store.AddAsync(ExternalLogin.Link(userId, GoogleIdentity(), Now));

		var loaded = await store.FindAsync(AuthProvider.Google, "google-subject-1");

		Assert.NotNull(loaded);
		Assert.Equal(userId, loaded.UserId);
		Assert.Equal(AuthProvider.Google, loaded.Provider);
		Assert.Equal("anna@example.com", loaded.Email);
		Assert.Equal(Now, loaded.LastLoginAt);
	}

	/// <summary>
	/// The same subject string at two providers is two different people.
	/// </summary>
	[Fact]
	public async Task Keeps_providers_apart_for_an_identical_subject()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var userId = await AddUserAsync(database);
		var store = new ExternalLoginStore(database.Connections);

		await store.AddAsync(ExternalLogin.Link(userId, GoogleIdentity("shared-id"), Now));

		Assert.NotNull(await store.FindAsync(AuthProvider.Google, "shared-id"));
		Assert.Null(await store.FindAsync(AuthProvider.GitHub, "shared-id"));
	}

	[Fact]
	public async Task Refuses_to_link_one_provider_account_twice()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var userId = await AddUserAsync(database);
		var store = new ExternalLoginStore(database.Connections);
		await store.AddAsync(ExternalLogin.Link(userId, GoogleIdentity(), Now));

		await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
			store.AddAsync(ExternalLogin.Link(userId, GoogleIdentity(), Now))
		);
	}

	[Fact]
	public async Task Round_trips_an_email_verification_token()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var userId = await AddUserAsync(database);
		var store = new EmailVerificationTokenStore(database.Connections);

		var issued = EmailVerificationToken.Issue(userId, "anna@example.com", Now, Lifetime);
		await store.AddAsync(issued.Verification);

		var loaded = await store.FindByTokenHashAsync(CredentialToken.Hash(issued.Token));

		Assert.NotNull(loaded);
		Assert.Equal("anna@example.com", loaded.Email);
		Assert.Equal(Now + Lifetime, loaded.ExpiresAt);
		Assert.True(loaded.IsRedeemable(Now));
	}

	[Fact]
	public async Task Update_persists_a_consumed_token()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var userId = await AddUserAsync(database);
		var store = new EmailVerificationTokenStore(database.Connections);
		var issued = EmailVerificationToken.Issue(userId, "anna@example.com", Now, Lifetime);
		await store.AddAsync(issued.Verification);

		issued.Verification.TryConsume(Now.AddMinutes(1));
		Assert.True(await store.ConsumeAsync(issued.Verification));
		Assert.False(await store.ConsumeAsync(issued.Verification));

		var loaded = await store.FindByTokenHashAsync(issued.Verification.TokenHash);

		Assert.NotNull(loaded);
		Assert.False(loaded.IsRedeemable(Now.AddMinutes(2)));
	}

	/// <summary>
	/// Resending must retire the previous link, or every copy of every earlier
	/// email stays a working key to the account.
	/// </summary>
	[Fact]
	public async Task Issuing_a_fresh_link_can_retire_the_outstanding_ones()
	{
		await using var database = await SqliteAuthTestDatabase.CreateAsync();
		var userId = await AddUserAsync(database);
		var store = new EmailVerificationTokenStore(database.Connections);
		var first = EmailVerificationToken.Issue(userId, "anna@example.com", Now, Lifetime);
		await store.AddAsync(first.Verification);

		var retired = await store.ConsumeOutstandingForUserAsync(userId, Now.AddMinutes(5));

		Assert.Equal(1, retired);
		var loaded = await store.FindByTokenHashAsync(first.Verification.TokenHash);
		Assert.NotNull(loaded);
		Assert.False(loaded.IsRedeemable(Now.AddMinutes(6)));
	}
}
