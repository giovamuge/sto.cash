namespace StoCash.Domain.Tests;

public class UserSessionTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
	private static readonly TimeSpan Idle = TimeSpan.FromDays(7);
	private static readonly TimeSpan Absolute = TimeSpan.FromDays(30);

	private static IssuedSession Issue() => UserSession.Issue(Guid.NewGuid(), Now, Idle, Absolute);

	[Fact]
	public void Issue_StoresOnlyTheDigestOfTheToken()
	{
		var issued = Issue();

		Assert.NotEmpty(issued.Token);
		Assert.Equal(CredentialToken.Hash(issued.Token), issued.Session.TokenHash);
		Assert.DoesNotContain(
			issued.Token,
			issued.Session.TokenHash,
			StringComparison.OrdinalIgnoreCase
		);
	}

	[Fact]
	public void Issue_StartsActiveWithBothDeadlinesSet()
	{
		var session = Issue().Session;

		Assert.True(session.IsActive(Now));
		Assert.Equal(Now + Idle, session.ExpiresAt);
		Assert.Equal(Now + Absolute, session.AbsoluteExpiresAt);
	}

	[Fact]
	public void IsActive_FalseOnceIdleDeadlinePasses()
	{
		var session = Issue().Session;

		Assert.False(session.IsActive(Now + Idle));
	}

	[Fact]
	public void Slide_ExtendsAnActiveSessionOnUse()
	{
		var session = Issue().Session;
		var later = Now.AddDays(3);

		var moved = session.Slide(later, Idle);

		Assert.True(moved);
		Assert.Equal(later + Idle, session.ExpiresAt);
		Assert.Equal(later, session.LastSeenAt);
	}

	/// <summary>
	/// Sliding must never outrun the absolute ceiling, otherwise a session
	/// that is merely used often would never require signing in again.
	/// </summary>
	[Fact]
	public void Slide_NeverPushesPastTheAbsoluteCeiling()
	{
		var session = Issue().Session;

		// Regular use, always inside the idle window, so the session stays
		// alive all the way to the ceiling.
		for (var day = 5; day <= 25; day += 5)
		{
			Assert.True(session.Slide(Now.AddDays(day), Idle));
		}

		// A further slide here would reach day 35 without the ceiling.
		session.Slide(Now.AddDays(28), Idle);

		Assert.Equal(Now + Absolute, session.ExpiresAt);
		Assert.False(session.IsActive(Now + Absolute));
	}

	/// <summary>
	/// Two requests moments apart must not each cost a database write.
	/// </summary>
	[Fact]
	public void Slide_ReportsNoChangeWhenTheDeadlineWouldNotMove()
	{
		var session = Issue().Session;

		var moved = session.Slide(Now, Idle);

		Assert.False(moved);
		Assert.Equal(Now + Idle, session.ExpiresAt);
	}

	[Fact]
	public void Slide_DoesNotResurrectAnExpiredSession()
	{
		var session = Issue().Session;
		var afterExpiry = Now + Idle + TimeSpan.FromHours(1);

		var moved = session.Slide(afterExpiry, Idle);

		Assert.False(moved);
		Assert.False(session.IsActive(afterExpiry));
	}

	[Fact]
	public void Revoke_TakesEffectImmediatelyAndOnlyOnce()
	{
		var session = Issue().Session;

		Assert.True(session.Revoke(Now));
		Assert.False(session.IsActive(Now));
		Assert.False(session.Revoke(Now));
	}

	[Fact]
	public void Slide_DoesNotResurrectARevokedSession()
	{
		var session = Issue().Session;
		session.Revoke(Now);

		Assert.False(session.Slide(Now.AddHours(1), Idle));
	}
}
