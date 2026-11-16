using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

/// <summary>
/// Where an external sign-in lands: on the linked account, on an existing one,
/// or on a new one. The middle case is the one with teeth — deciding an
/// external identity may claim an account that already exists.
/// </summary>
public class ExternalSignInServiceTests : IAsyncLifetime
{
	private static readonly DateTimeOffset Now = new(2026, 3, 14, 15, 9, 26, TimeSpan.Zero);

	private SqliteAuthTestDatabase _database = null!;
	private UserStore _users = null!;
	private ExternalLoginStore _logins = null!;
	private ExternalSignInService _sut = null!;

	public async Task InitializeAsync()
	{
		_database = await SqliteAuthTestDatabase.CreateAsync();
		_users = new UserStore(_database.Connections);
		_logins = new ExternalLoginStore(_database.Connections);

		_sut = new ExternalSignInService(
			_users,
			_logins,
			new UserSessionStore(_database.Connections),
			new FakeTimeProvider(Now),
			Options.Create(
				new AuthOptions
				{
					SessionIdleLifetime = TimeSpan.FromDays(7),
					SessionAbsoluteLifetime = TimeSpan.FromDays(30),
				}
			)
		);
	}

	public async Task DisposeAsync() => await _database.DisposeAsync();

	private static ExternalIdentity Identity(
		string subject = "google-1",
		string email = "anna@example.com",
		bool emailVerified = true
	) => new(AuthProvider.Google, subject, email, emailVerified, "Anna");

	[Fact]
	public async Task A_first_sign_in_creates_the_account_and_links_it()
	{
		var outcome = await _sut.SignInAsync(Identity(), null);

		Assert.Equal(ExternalSignInResult.Success, outcome.Result);
		Assert.NotNull(outcome.SessionToken);
		Assert.Equal("anna@example.com", outcome.User!.Email);
		Assert.False(outcome.User.IsGuest);
		Assert.True(outcome.User.IsEmailVerified);

		Assert.NotNull(await _logins.FindAsync(AuthProvider.Google, "google-1"));
	}

	/// <summary>
	/// The link is keyed on the provider's subject, so returning with a
	/// changed address must land on the same account rather than a second one.
	/// </summary>
	[Fact]
	public async Task A_returning_user_lands_on_the_same_account_after_changing_their_address()
	{
		var first = await _sut.SignInAsync(Identity(), null);

		var second = await _sut.SignInAsync(Identity(email: "anna.new@example.com"), null);

		Assert.Equal(ExternalSignInResult.Success, second.Result);
		Assert.Equal(first.User!.Id, second.User!.Id);
		Assert.Equal("anna@example.com", second.User.Email);
	}

	[Fact]
	public async Task A_verified_address_claims_the_proven_account_that_already_holds_it()
	{
		var existing = User.Register("anna@example.com", "Anna", "hash", Now);
		existing.TryVerifyEmail("anna@example.com", Now);
		await _users.AddAsync(existing);

		var outcome = await _sut.SignInAsync(Identity(emailVerified: true), null);

		Assert.Equal(ExternalSignInResult.Success, outcome.Result);
		Assert.Equal(existing.Id, outcome.User!.Id);
	}

	/// <summary>
	/// Pre-hijacking: a stranger registers Anna's address with their own
	/// password and waits. When Anna arrives through Google she must not be
	/// joined to it — its password and sessions would still be the stranger's.
	/// The flow removes such an account first; reached without that, the
	/// sign-in is refused rather than linked.
	/// </summary>
	[Fact]
	public async Task An_account_nobody_proved_is_never_adopted()
	{
		var squatted = User.Register("anna@example.com", "Mallory", "hash", Now);
		await _users.AddAsync(squatted);

		Assert.Equal(squatted.Id, await _sut.FindUnprovenHolderAsync(Identity()));

		var outcome = await _sut.SignInAsync(Identity(), null);

		Assert.Equal(ExternalSignInResult.UnprovenAccountCollision, outcome.Result);
		Assert.Null(outcome.SessionToken);
		Assert.Null(await _logins.FindAsync(AuthProvider.Google, "google-1"));
	}

	[Fact]
	public async Task A_guest_or_a_proven_account_is_not_an_unproven_holder()
	{
		await _users.AddAsync(User.Guest("guest@example.com", Now));
		var proven = User.Register("anna@example.com", "Anna", "hash", Now);
		proven.TryVerifyEmail("anna@example.com", Now);
		await _users.AddAsync(proven);

		Assert.Null(await _sut.FindUnprovenHolderAsync(Identity(email: "guest@example.com")));
		Assert.Null(await _sut.FindUnprovenHolderAsync(Identity()));
	}

	/// <summary>
	/// The account-takeover case. Anyone can put someone else's address on an
	/// unverified profile, so without the provider vouching for it this must
	/// not reach the existing account — and must not create a duplicate either.
	/// </summary>
	[Fact]
	public async Task An_unverified_address_can_never_claim_an_existing_account()
	{
		var victim = User.Register("anna@example.com", "Anna", "hash", Now);
		await _users.AddAsync(victim);

		var outcome = await _sut.SignInAsync(Identity(emailVerified: false), null);

		Assert.Equal(ExternalSignInResult.UnverifiedEmailCollision, outcome.Result);
		Assert.Null(outcome.SessionToken);
		Assert.Null(await _logins.FindAsync(AuthProvider.Google, "google-1"));

		var untouched = await _users.FindByIdAsync(victim.Id);
		Assert.Equal("hash", untouched!.PasswordHash);
	}

	/// <summary>
	/// An unverified address nobody holds is still fine for a brand-new
	/// account: there is nothing to take over.
	/// </summary>
	[Fact]
	public async Task An_unverified_address_may_still_open_a_new_account()
	{
		var outcome = await _sut.SignInAsync(Identity(emailVerified: false), null);

		Assert.Equal(ExternalSignInResult.Success, outcome.Result);
		Assert.False(outcome.User!.IsEmailVerified);
	}

	/// <summary>
	/// Someone invited to a shared expense before they ever signed up: the
	/// guest becomes a real account, keeping its id and everything already
	/// attributed to it.
	/// </summary>
	[Fact]
	public async Task A_guest_is_promoted_in_place_rather_than_duplicated()
	{
		var guest = User.Guest("anna@example.com", Now);
		await _users.AddAsync(guest);

		var outcome = await _sut.SignInAsync(Identity(), null);

		Assert.Equal(ExternalSignInResult.Success, outcome.Result);
		Assert.Equal(guest.Id, outcome.User!.Id);
		Assert.False(outcome.User.IsGuest);
		Assert.True(outcome.User.IsEmailVerified);
	}
}
