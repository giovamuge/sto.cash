namespace StoCash.Worker.Tests;

public sealed class PlanJobTests
{
	[Fact]
	public void A_date_means_pro_through_the_whole_of_that_day_in_utc()
	{
		Assert.True(PlanJob.TryParseUntil("2027-12-17", out var until));
		Assert.Equal(new DateTimeOffset(2027, 12, 18, 0, 0, 0, TimeSpan.Zero), until);
	}

	[Fact]
	public void Free_ends_pro()
	{
		Assert.True(PlanJob.TryParseUntil("FREE", out var until));
		Assert.Null(until);
	}

	[Theory]
	[InlineData("17/12/2027")]
	[InlineData("pro")]
	[InlineData("")]
	public void Anything_else_is_refused(string value) =>
		Assert.False(PlanJob.TryParseUntil(value, out _));
}
