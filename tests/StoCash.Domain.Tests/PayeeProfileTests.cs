using StoCash.Domain.Profiles;

namespace StoCash.Domain.Tests;

public class PayeeProfileTests
{
	private static readonly DateTimeOffset Now = new(2026, 9, 1, 12, 0, 0, TimeSpan.Zero);

	private static PayeeProfile Create(string slug = "mario") =>
		PayeeProfile.Create(Guid.NewGuid(), slug, "Mario Rossi", [Guid.NewGuid()], Now);

	[Fact]
	public void Create_IsPublishedAndOpenByDefault()
	{
		var profile = Create();

		Assert.True(profile.IsPublished);
		Assert.False(profile.RequiresPasscode);
		Assert.True(profile.HasValidAccess(null, Now));
	}

	[Fact]
	public void Create_RefusesAProfileShowingNothing()
	{
		Assert.Throws<ArgumentException>(() =>
			PayeeProfile.Create(Guid.NewGuid(), "mario", "Mario", [], Now)
		);
	}

	[Fact]
	public void Update_LeavesTheProfileUntouchedWhenRejected()
	{
		var profile = Create();

		Assert.Throws<ArgumentException>(() =>
			profile.Update("payments", "Other", null, [Guid.NewGuid()], true, Now)
		);

		Assert.Equal("mario", profile.Slug);
		Assert.Equal("Mario Rossi", profile.DisplayName);
	}

	[Fact]
	public void Passcode_OpensWithTheRightCodeOnly()
	{
		var profile = Create();
		profile.SetPasscode("482915", Now);

		Assert.Equal(PasscodeCheck.Rejected, profile.CheckPasscode("000000", Now));
		Assert.Equal(PasscodeCheck.Accepted, profile.CheckPasscode("482915", Now));
	}

	[Theory]
	[InlineData("12345")]
	[InlineData("1234567")]
	[InlineData("12a456")]
	public void SetPasscode_RefusesAnythingButSixDigits(string passcode)
	{
		Assert.Throws<ArgumentException>(() => Create().SetPasscode(passcode, Now));
	}

	[Fact]
	public void Passcode_LocksOutAfterFiveWrongAnswers_EvenForTheRightCode()
	{
		var profile = Create();
		profile.SetPasscode("482915", Now);

		for (var attempt = 1; attempt < PayeeProfile.MaxFailedAttempts; attempt++)
		{
			Assert.Equal(PasscodeCheck.Rejected, profile.CheckPasscode("000000", Now));
		}

		Assert.Equal(PasscodeCheck.LockedOut, profile.CheckPasscode("000000", Now));
		Assert.Equal(PasscodeCheck.LockedOut, profile.CheckPasscode("482915", Now));
		Assert.Equal(
			PasscodeCheck.Accepted,
			profile.CheckPasscode("482915", Now + PayeeProfile.Lockout + TimeSpan.FromSeconds(1))
		);
	}

	[Fact]
	public void AccessToken_OpensTheProfileUntilItExpires()
	{
		var profile = Create();
		profile.SetPasscode("482915", Now);
		var token = profile.IssueAccessToken(Now.AddHours(2));

		Assert.False(profile.HasValidAccess(null, Now));
		Assert.True(profile.HasValidAccess(token, Now.AddHours(1)));
		Assert.False(profile.HasValidAccess(token, Now.AddHours(3)));
	}

	[Fact]
	public void AccessToken_IsRevokedWhenTheCodeChanges()
	{
		var profile = Create();
		profile.SetPasscode("482915", Now);
		var token = profile.IssueAccessToken(Now.AddHours(2));

		profile.SetPasscode("111111", Now);

		Assert.False(profile.HasValidAccess(token, Now));
	}

	[Fact]
	public void AccessToken_DoesNotOpenAnotherProfile()
	{
		var first = Create("mario");
		first.SetPasscode("482915", Now);
		var second = Create("anna");
		second.SetPasscode("482915", Now);

		var token = first.IssueAccessToken(Now.AddHours(2));

		Assert.False(second.HasValidAccess(token, Now));
	}

	[Theory]
	[InlineData("")]
	[InlineData("not-a-token")]
	[InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
	[InlineData(
		"AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA"
	)]
	public void AccessToken_RefusesGarbage(string token)
	{
		var profile = Create();
		profile.SetPasscode("482915", Now);

		Assert.False(profile.HasValidAccess(token, Now));
	}
}
