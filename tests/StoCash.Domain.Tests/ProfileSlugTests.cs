using StoCash.Domain.Profiles;

namespace StoCash.Domain.Tests;

public class ProfileSlugTests
{
	[Theory]
	[InlineData("mario", "mario")]
	[InlineData("  Mario-Rossi ", "mario-rossi")]
	[InlineData("m4r", "m4r")]
	public void Normalize_AcceptsWhatPeopleType(string input, string expected)
	{
		Assert.Equal(expected, ProfileSlug.Normalize(input));
	}

	[Theory]
	[InlineData("ab")]
	[InlineData("-mario")]
	[InlineData("mario-")]
	[InlineData("mario--rossi")]
	[InlineData("mario rossi")]
	[InlineData("mario.rossi")]
	[InlineData("màrio")]
	[InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
	public void Normalize_RefusesWhatWouldNotSurviveBeingShared(string input)
	{
		Assert.Null(ProfileSlug.Normalize(input));
	}

	/// <summary>The link lives at the site root, beside the console's own pages.</summary>
	[Theory]
	[InlineData("payments")]
	[InlineData("settings")]
	[InlineData("PAY")]
	[InlineData("signin")]
	public void Normalize_RefusesTheApplicationsOwnRoutes(string input)
	{
		Assert.Null(ProfileSlug.Normalize(input));
	}
}
