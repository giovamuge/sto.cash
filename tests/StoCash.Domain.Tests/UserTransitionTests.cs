namespace StoCash.Domain.Tests;

public class UserTransitionTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static ExternalIdentity GoogleIdentity() =>
		new(AuthProvider.Google, "google-subject-1", "anna@example.com", true, "Anna");

	/// <summary>
	/// The upgrade keeps the same id, which is the entire reason guests and
	/// registered users share a table: anything already attributed to the
	/// guest stays attached without a data migration.
	/// </summary>
	[Fact]
	public void TryPromoteToRegistered_KeepsTheIdentityItAlreadyHad()
	{
		var user = User.Guest("anna@example.com", Now);
		var originalId = user.Id;
		var later = Now.AddDays(3);

		var promoted = user.TryPromoteToRegistered("Anna", "hash", later);

		Assert.True(promoted);
		Assert.Equal(originalId, user.Id);
		Assert.Equal(Now, user.CreatedAt);
		Assert.Equal(later, user.RegisteredAt);
		Assert.False(user.IsGuest);
	}

	/// <summary>
	/// A guest invited by email who later signs in with Google is promoted
	/// without ever choosing a password.
	/// </summary>
	[Fact]
	public void TryPromoteToRegistered_AcceptsAPromotionWithoutAPassword()
	{
		var user = User.Guest("anna@example.com", Now);

		var promoted = user.TryPromoteToRegistered("Anna", passwordHash: null, Now);

		Assert.True(promoted);
		Assert.False(user.IsGuest);
		Assert.False(user.CanSignInWithPassword);
	}

	[Fact]
	public void TryPromoteToRegistered_RefusesAnAccountThatAlreadyExists()
	{
		var user = User.Register("anna@example.com", "Anna", "original", Now);

		var promoted = user.TryPromoteToRegistered("Impostor", "attacker", Now.AddDays(1));

		Assert.False(promoted);
		Assert.Equal("original", user.PasswordHash);
		Assert.Equal("Anna", user.DisplayName);
	}

	[Fact]
	public void SetPassword_GivesAnExternalOnlyAccountAPassword()
	{
		var user = User.RegisterExternal(GoogleIdentity(), Now);

		user.SetPassword("chosen");

		Assert.True(user.CanSignInWithPassword);
		Assert.Equal("chosen", user.PasswordHash);
	}

	[Fact]
	public void SetPassword_RejectsABlankHash()
	{
		var user = User.Register("anna@example.com", "Anna", "original", Now);

		Assert.Throws<ArgumentException>(() => user.SetPassword("  "));
	}

	[Fact]
	public void TryVerifyEmail_MarksTheAddressProven()
	{
		var user = User.Register("anna@example.com", "Anna", "hash", Now);
		var later = Now.AddMinutes(10);

		Assert.True(user.TryVerifyEmail("anna@example.com", later));
		Assert.True(user.IsEmailVerified);
		Assert.Equal(later, user.EmailVerifiedAt);
	}

	/// <summary>
	/// A link issued for one address proves nothing about a different one.
	/// </summary>
	[Fact]
	public void TryVerifyEmail_RefusesALinkIssuedForAnotherAddress()
	{
		var user = User.Register("anna@example.com", "Anna", "hash", Now);

		Assert.False(user.TryVerifyEmail("someone.else@example.com", Now));
		Assert.False(user.IsEmailVerified);
	}

	[Fact]
	public void TryVerifyEmail_IgnoresAReplayedLink()
	{
		var user = User.Register("anna@example.com", "Anna", "hash", Now);
		user.TryVerifyEmail("anna@example.com", Now);

		Assert.False(user.TryVerifyEmail("anna@example.com", Now.AddDays(1)));
		Assert.Equal(Now, user.EmailVerifiedAt);
	}
}
