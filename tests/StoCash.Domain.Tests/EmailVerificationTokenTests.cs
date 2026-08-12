namespace StoCash.Domain.Tests;

public class EmailVerificationTokenTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
	private static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

	private static IssuedEmailVerification Issue(string email = "anna@example.com") =>
		EmailVerificationToken.Issue(Guid.NewGuid(), email, Now, Lifetime);

	/// <summary>
	/// The link is a bearer credential: whoever holds it confirms the account,
	/// so the database must not contain anything that reproduces it.
	/// </summary>
	[Fact]
	public void Issue_StoresOnlyTheDigestOfTheToken()
	{
		var issued = Issue();

		Assert.StartsWith(
			CredentialToken.EmailVerificationPrefix,
			issued.Token,
			StringComparison.Ordinal
		);
		Assert.Equal(CredentialToken.Hash(issued.Token), issued.Verification.TokenHash);
		Assert.DoesNotContain(
			issued.Token,
			issued.Verification.TokenHash,
			StringComparison.OrdinalIgnoreCase
		);
	}

	[Fact]
	public void Issue_CapturesTheAddressBeingProven()
	{
		var issued = Issue("anna@example.com");

		Assert.Equal("anna@example.com", issued.Verification.Email);
		Assert.Equal(Now + Lifetime, issued.Verification.ExpiresAt);
		Assert.True(issued.Verification.IsRedeemable(Now));
	}

	[Fact]
	public void Issue_RejectsABlankAddress()
	{
		Assert.Throws<ArgumentException>(() =>
			EmailVerificationToken.Issue(Guid.NewGuid(), "  ", Now, Lifetime)
		);
	}

	[Fact]
	public void Issue_RejectsANonPositiveLifetime()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() =>
			EmailVerificationToken.Issue(Guid.NewGuid(), "a@b.com", Now, TimeSpan.Zero)
		);
	}

	[Fact]
	public void TryConsume_SpendsTheTokenOnce()
	{
		var verification = Issue().Verification;

		Assert.True(verification.TryConsume(Now));
		Assert.Equal(Now, verification.ConsumedAt);
		Assert.False(verification.IsRedeemable(Now));
	}

	[Fact]
	public void TryConsume_RefusesAReplayedLink()
	{
		var verification = Issue().Verification;
		verification.TryConsume(Now);

		Assert.False(verification.TryConsume(Now.AddMinutes(1)));
		Assert.Equal(Now, verification.ConsumedAt);
	}

	[Fact]
	public void TryConsume_RefusesAnExpiredLink()
	{
		var verification = Issue().Verification;

		Assert.False(verification.TryConsume(Now + Lifetime));
		Assert.Null(verification.ConsumedAt);
	}
}
