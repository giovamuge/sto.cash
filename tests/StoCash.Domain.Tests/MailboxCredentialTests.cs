namespace StoCash.Domain.Tests;

public class MailboxCredentialTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static MailboxCredential Credential() =>
		MailboxCredential.Create(Guid.NewGuid(), "Anna@Gmail.com", [1, 2, 3], Now);

	[Fact]
	public void Pauses_after_repeated_refused_grants_only()
	{
		var credential = Credential();

		for (var attempt = 0; attempt < 20; attempt++)
		{
			credential.RecordFailure("google unavailable", authentication: false, Now);
		}
		Assert.True(credential.IsActive);

		for (var attempt = 0; attempt < MailboxCredential.MaxConsecutiveFailures; attempt++)
		{
			credential.RecordFailure("access revoked", authentication: true, Now);
		}
		Assert.False(credential.IsActive);
	}

	[Fact]
	public void A_success_clears_the_count()
	{
		var credential = Credential();
		credential.RecordFailure("access revoked", authentication: true, Now);

		credential.RecordSuccess(Now);

		Assert.Equal(0, credential.ConsecutiveFailures);
		Assert.Null(credential.LastError);
		Assert.Equal("anna@gmail.com", credential.AccountEmail);
	}

	/// <summary>An inbox's history is not ours to read: the boundary starts at consent.</summary>
	[Fact]
	public void Watches_from_the_moment_access_was_granted()
	{
		Assert.Equal(Now.ToUnixTimeMilliseconds(), Credential().WatchFrom);
	}

	[Fact]
	public void The_boundary_only_moves_forward()
	{
		var credential = Credential();
		var later = Now.AddMinutes(5).ToUnixTimeMilliseconds();

		credential.Advance(later);
		credential.Advance(Now.ToUnixTimeMilliseconds());

		Assert.Equal(later, credential.WatchFrom);
	}

	[Fact]
	public void A_grant_without_a_token_is_refused()
	{
		Assert.Throws<ArgumentException>(() =>
			MailboxCredential.Create(Guid.NewGuid(), "anna@gmail.com", [], Now)
		);
	}
}
