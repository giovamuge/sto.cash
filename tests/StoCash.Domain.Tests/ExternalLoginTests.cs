namespace StoCash.Domain.Tests;

public class ExternalLoginTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static ExternalIdentity Identity(
		AuthProvider provider = AuthProvider.Google,
		string subject = "google-subject-1",
		string email = "anna@example.com",
		bool emailVerified = true
	) => new(provider, subject, email, emailVerified, "Anna");

	[Fact]
	public void Link_KeysOnTheProviderSubjectNotTheEmail()
	{
		var userId = Guid.NewGuid();

		var login = ExternalLogin.Link(userId, Identity(), Now);

		Assert.Equal(userId, login.UserId);
		Assert.Equal(AuthProvider.Google, login.Provider);
		Assert.Equal("google-subject-1", login.Subject);
		Assert.Equal(Now, login.CreatedAt);
		Assert.Equal(Now, login.LastLoginAt);
	}

	[Fact]
	public void Link_RejectsAMissingSubject()
	{
		Assert.Throws<ArgumentException>(() =>
			ExternalLogin.Link(Guid.NewGuid(), Identity(subject: "  "), Now)
		);
	}

	/// <summary>
	/// Changing the address at the provider must not detach the link — that is
	/// the whole reason the subject, and not the email, is the key.
	/// </summary>
	[Fact]
	public void RecordLogin_FollowsAnAddressChangeWithoutBreakingTheLink()
	{
		var login = ExternalLogin.Link(Guid.NewGuid(), Identity(), Now);
		var later = Now.AddMonths(6);

		login.RecordLogin(Identity(email: "anna.new@example.com"), later);

		Assert.Equal("google-subject-1", login.Subject);
		Assert.Equal("anna.new@example.com", login.Email);
		Assert.Equal(later, login.LastLoginAt);
	}

	/// <summary>
	/// Apple only reveals the address on the first authorization, so later
	/// sign-ins carry none. That must not wipe what we already knew.
	/// </summary>
	[Fact]
	public void RecordLogin_KeepsTheKnownAddressWhenTheProviderSendsNone()
	{
		var login = ExternalLogin.Link(Guid.NewGuid(), Identity(AuthProvider.Apple), Now);
		var later = Now.AddDays(1);

		login.RecordLogin(Identity(AuthProvider.Apple, email: ""), later);

		Assert.Equal("anna@example.com", login.Email);
		Assert.Equal(later, login.LastLoginAt);
	}

	/// <summary>
	/// The verified flag has to survive alongside the address: it is what
	/// decides whether an existing account may be claimed or only a new one
	/// created.
	/// </summary>
	[Fact]
	public void ExternalIdentity_CarriesTheVerifiedFlagWithTheAddress()
	{
		var unverified = Identity(emailVerified: false);

		Assert.False(unverified.EmailVerified);
		Assert.Equal("anna@example.com", unverified.Email);
	}
}
