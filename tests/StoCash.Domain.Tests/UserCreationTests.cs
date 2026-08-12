namespace StoCash.Domain.Tests;

public class UserCreationTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static ExternalIdentity GoogleIdentity(bool emailVerified = true) =>
		new(AuthProvider.Google, "google-subject-1", "anna@example.com", emailVerified, "Anna");

	[Fact]
	public void Guest_CannotSignInAtAll()
	{
		var user = User.Guest("anna@example.com", Now);

		Assert.True(user.IsGuest);
		Assert.False(user.CanSignInWithPassword);
		Assert.Null(user.PasswordHash);
		Assert.Null(user.RegisteredAt);
		Assert.Equal(Now, user.CreatedAt);
	}

	[Fact]
	public void Register_ProducesAPasswordCapableUser()
	{
		var user = User.Register("anna@example.com", "Anna", "hash", Now);

		Assert.False(user.IsGuest);
		Assert.True(user.CanSignInWithPassword);
		Assert.Equal("Anna", user.DisplayName);
		Assert.Equal(Now, user.RegisteredAt);
	}

	[Fact]
	public void Register_StartsUnverifiedUntilTheLinkIsRedeemed()
	{
		var user = User.Register("anna@example.com", "Anna", "hash", Now);

		Assert.False(user.IsEmailVerified);
	}

	/// <summary>
	/// Someone who signed in with Google is registered but will never hold a
	/// password. Treating "no password" as "guest" would lock them out of
	/// their own account.
	/// </summary>
	[Fact]
	public void RegisterExternal_IsRegisteredButHasNoPassword()
	{
		var user = User.RegisterExternal(GoogleIdentity(), Now);

		Assert.False(user.IsGuest);
		Assert.False(user.CanSignInWithPassword);
		Assert.Equal(Now, user.RegisteredAt);
	}

	/// <summary>
	/// Asking a Google user to confirm an address Google just confirmed is
	/// friction with no security value.
	/// </summary>
	[Fact]
	public void RegisterExternal_TrustsAProviderThatAssertsTheAddressIsVerified()
	{
		var user = User.RegisterExternal(GoogleIdentity(emailVerified: true), Now);

		Assert.True(user.IsEmailVerified);
		Assert.Equal(Now, user.EmailVerifiedAt);
	}

	[Fact]
	public void RegisterExternal_DoesNotTrustAnUnverifiedProviderAddress()
	{
		var user = User.RegisterExternal(GoogleIdentity(emailVerified: false), Now);

		Assert.False(user.IsEmailVerified);
	}

	[Theory]
	[InlineData("Anna@Example.COM")]
	[InlineData("  anna@example.com  ")]
	public void Create_NormalizesTheEmailToASingleIdentity(string email)
	{
		var user = User.Guest(email, Now);

		Assert.Equal("anna@example.com", user.Email);
	}

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	[InlineData("no-at-sign")]
	[InlineData("@example.com")]
	[InlineData("anna@")]
	[InlineData("anna@@example.com")]
	[InlineData("anna doe@example.com")]
	public void Create_RejectsAnUnusableEmail(string email)
	{
		Assert.Throws<ArgumentException>(() => User.Guest(email, Now));
	}
}
