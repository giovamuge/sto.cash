namespace StoCash.Domain.Tests;

public class ApiClientTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static IssuedApiKey Issue(
		IReadOnlyList<string>? scopes = null,
		DateTimeOffset? expiresAt = null
	) => ApiClient.Issue(Guid.NewGuid(), "Deploy script", scopes, Now, expiresAt);

	[Fact]
	public void Issue_KeepsOnlyTheDigestAndAShortPreview()
	{
		var issued = Issue();

		Assert.StartsWith(CredentialToken.ApiKeyPrefix, issued.Secret, StringComparison.Ordinal);
		Assert.Equal(CredentialToken.Hash(issued.Secret), issued.Client.SecretHash);
		Assert.Equal(issued.Secret[..7], issued.Client.KeyPreview);
		Assert.StartsWith(issued.Client.KeyPreview, issued.Secret, StringComparison.Ordinal);
	}

	[Fact]
	public void Issue_StartsActiveWithoutAnExpiryByDefault()
	{
		var client = Issue().Client;

		Assert.True(client.IsActive(Now));
		Assert.True(client.IsActive(Now.AddYears(5)));
		Assert.Null(client.ExpiresAt);
		Assert.Null(client.LastUsedAt);
	}

	[Fact]
	public void Issue_HonoursAnOptionalExpiry()
	{
		var client = Issue(expiresAt: Now.AddDays(30)).Client;

		Assert.True(client.IsActive(Now.AddDays(29)));
		Assert.False(client.IsActive(Now.AddDays(30)));
	}

	[Fact]
	public void Issue_RejectsAnExpiryInThePast()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => Issue(expiresAt: Now.AddDays(-1)));
	}

	[Fact]
	public void Issue_RejectsABlankName()
	{
		Assert.Throws<ArgumentException>(() => ApiClient.Issue(Guid.NewGuid(), "  ", null, Now));
	}

	/// <summary>
	/// Narrowing is opt-in: a key with no scopes reaches everything, which is
	/// how both Stripe and GitHub treat their unrestricted keys.
	/// </summary>
	[Fact]
	public void HasScope_TreatsAnUnscopedKeyAsUnrestricted()
	{
		var client = Issue().Client;

		Assert.True(client.HasScope("payments:write"));
	}

	[Fact]
	public void HasScope_RestrictsAKeyOnceScopesAreSet()
	{
		var client = Issue(["payments:read"]).Client;

		Assert.True(client.HasScope("payments:read"));
		Assert.True(client.HasScope("PAYMENTS:READ"));
		Assert.False(client.HasScope("payments:write"));
	}

	[Fact]
	public void Issue_DropsBlankScopeEntries()
	{
		var client = Issue(["payments:read", "  ", ""]).Client;

		Assert.Equal(["payments:read"], client.Scopes);
	}

	/// <summary>
	/// Last-used tracking must not turn every authenticated request into a
	/// write, so it only moves once past a coarse resolution.
	/// </summary>
	[Fact]
	public void TouchLastUsed_OnlyMovesOncePastTheResolution()
	{
		var client = Issue().Client;
		var resolution = TimeSpan.FromMinutes(5);

		Assert.True(client.TouchLastUsed(Now, resolution));
		Assert.False(client.TouchLastUsed(Now.AddMinutes(1), resolution));
		Assert.True(client.TouchLastUsed(Now.AddMinutes(6), resolution));
		Assert.Equal(Now.AddMinutes(6), client.LastUsedAt);
	}

	[Fact]
	public void Revoke_TakesEffectImmediatelyAndOnlyOnce()
	{
		var client = Issue().Client;

		Assert.True(client.Revoke(Now));
		Assert.False(client.IsActive(Now));
		Assert.False(client.Revoke(Now));
	}
}
