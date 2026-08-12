namespace StoCash.Domain.Tests;

public class OAuthAuthorizationStateTests
{
	private static readonly DateTimeOffset Now = new(2026, 3, 14, 15, 9, 26, TimeSpan.Zero);
	private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

	private static IssuedAuthorizationState Issue(string? returnUrl = null) =>
		OAuthAuthorizationState.Issue(AuthProvider.Google, returnUrl, Now, Lifetime);

	/// <summary>
	/// The state travels through the browser's address bar, so the database
	/// must hold only its digest — as with every other token StoCash issues.
	/// </summary>
	[Fact]
	public void Issue_StoresOnlyTheDigestOfTheState()
	{
		var issued = Issue();

		Assert.StartsWith(
			CredentialToken.OAuthStatePrefix,
			issued.StateToken,
			StringComparison.Ordinal
		);
		Assert.Equal(CredentialToken.Hash(issued.StateToken), issued.State.StateHash);
		Assert.DoesNotContain(
			issued.StateToken,
			issued.State.StateHash,
			StringComparison.OrdinalIgnoreCase
		);
	}

	/// <summary>
	/// The verifier is the opposite case: it has to be sent verbatim to the
	/// provider, so it is kept in clear and protected by being short-lived
	/// and single-use. Only its hash ever leaves the process.
	/// </summary>
	[Fact]
	public void Issue_KeepsTheVerifierRecoverableAndPublishesOnlyItsChallenge()
	{
		var issued = Issue();

		Assert.Equal(43, issued.State.CodeVerifier.Length);
		Assert.Equal(Pkce.Challenge(issued.State.CodeVerifier), issued.CodeChallenge);
		Assert.NotEqual(issued.State.CodeVerifier, issued.CodeChallenge);
	}

	[Fact]
	public void Issue_StartsRedeemableAndRecordsTheProvider()
	{
		var issued = Issue();

		Assert.Equal(AuthProvider.Google, issued.State.Provider);
		Assert.True(issued.State.IsRedeemable(Now));
		Assert.Equal(Now + Lifetime, issued.State.ExpiresAt);
	}

	[Fact]
	public void Issue_CarriesTheReturnUrlItWasGiven()
	{
		Assert.Equal("/payments", Issue("/payments").State.ReturnUrl);
		Assert.Null(Issue().State.ReturnUrl);
	}

	[Fact]
	public void Issue_RejectsANonPositiveLifetime()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() =>
			OAuthAuthorizationState.Issue(AuthProvider.Google, null, Now, TimeSpan.Zero)
		);
	}

	/// <summary>
	/// A replayed callback is the classic CSRF shape for this flow, so the
	/// second attempt has to be refused.
	/// </summary>
	[Fact]
	public void TryConsume_SucceedsOnceAndRefusesTheReplay()
	{
		var state = Issue().State;

		Assert.True(state.TryConsume(Now));
		Assert.False(state.TryConsume(Now));
		Assert.False(state.IsRedeemable(Now));
	}

	[Fact]
	public void TryConsume_RefusesAnAttemptThatSatTooLong()
	{
		var state = Issue().State;

		Assert.False(state.TryConsume(Now + Lifetime));
		Assert.Null(state.ConsumedAt);
	}
}
