namespace StoCash.Domain.Tests;

public class MailboxCredentialTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static MailboxCredential Credential() =>
		MailboxCredential.Create(
			Guid.NewGuid(),
			"IMAP.Gmail.com",
			993,
			true,
			"anna@gmail.com",
			[1, 2, 3]
		);

	[Fact]
	public void Pauses_after_repeated_refused_logins_only()
	{
		var credential = Credential();

		for (var attempt = 0; attempt < 20; attempt++)
		{
			credential.RecordFailure("unreachable", authentication: false, Now);
		}
		Assert.True(credential.IsActive);

		for (var attempt = 0; attempt < MailboxCredential.MaxConsecutiveFailures; attempt++)
		{
			credential.RecordFailure("authentication failed", authentication: true, Now);
		}
		Assert.False(credential.IsActive);
	}

	[Fact]
	public void A_success_clears_the_count()
	{
		var credential = Credential();
		credential.RecordFailure("authentication failed", authentication: true, Now);

		credential.RecordSuccess(Now);

		Assert.Equal(0, credential.ConsecutiveFailures);
		Assert.Null(credential.LastError);
		Assert.Equal("imap.gmail.com", credential.Host);
	}
}
