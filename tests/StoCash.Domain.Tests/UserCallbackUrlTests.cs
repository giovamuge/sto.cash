namespace StoCash.Domain.Tests;

/// <summary>
/// The callback URL a user's payments inherit. It lives on the account rather
/// than being asked for on every payment, so the rules that matter are about
/// setting, replacing and — above all — clearing it.
/// </summary>
public class UserCallbackUrlTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static User NewUser() => User.Register("anna@example.com", "Anna", "hash", Now);

	[Fact]
	public void ANewUserHasNoCallbackConfigured()
	{
		Assert.Null(NewUser().DefaultCallbackUrl);
	}

	[Fact]
	public void SetDefaultCallbackUrl_KeepsAValidUrl()
	{
		var user = NewUser();

		user.SetDefaultCallbackUrl("https://example.com/hook?token={token}");

		Assert.Equal("https://example.com/hook?token={token}", user.DefaultCallbackUrl);
	}

	[Fact]
	public void SetDefaultCallbackUrl_Replaces()
	{
		var user = NewUser();

		user.SetDefaultCallbackUrl("https://old.example.com/hook");
		user.SetDefaultCallbackUrl("https://new.example.com/hook");

		Assert.Equal("https://new.example.com/hook", user.DefaultCallbackUrl);
	}

	/// <summary>
	/// Clearing it is the only way to stop callbacks without deleting the
	/// account, so blank input must not be mistaken for "leave it alone".
	/// </summary>
	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public void SetDefaultCallbackUrl_ClearsOnBlankInput(string? input)
	{
		var user = NewUser();
		user.SetDefaultCallbackUrl("https://example.com/hook");

		user.SetDefaultCallbackUrl(input);

		Assert.Null(user.DefaultCallbackUrl);
	}

	/// <summary>
	/// Refused here rather than at the first payment that tries to use it: a
	/// typo should fail in the settings form the user is looking at.
	/// </summary>
	[Theory]
	[InlineData("not-a-url")]
	[InlineData("ftp://example.com/hook")]
	[InlineData("/relative/path")]
	public void SetDefaultCallbackUrl_RefusesAMalformedUrl(string input)
	{
		var user = NewUser();

		Assert.Throws<ArgumentException>(() => user.SetDefaultCallbackUrl(input));
	}

	/// <summary>
	/// A refused value must not have half-applied: the previously working
	/// callback still stands.
	/// </summary>
	[Fact]
	public void SetDefaultCallbackUrl_LeavesThePreviousValueOnRefusal()
	{
		var user = NewUser();
		user.SetDefaultCallbackUrl("https://example.com/hook");

		Assert.Throws<ArgumentException>(() => user.SetDefaultCallbackUrl("not-a-url"));

		Assert.Equal("https://example.com/hook", user.DefaultCallbackUrl);
	}

	[Fact]
	public void Rehydrate_RestoresTheConfiguredCallback()
	{
		var user = User.Rehydrate(
			Guid.NewGuid(),
			"anna@example.com",
			"Anna",
			"hash",
			Now,
			Now,
			Now,
			"https://example.com/hook"
		);

		Assert.Equal("https://example.com/hook", user.DefaultCallbackUrl);
	}
}
