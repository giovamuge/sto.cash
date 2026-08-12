using System.Text.RegularExpressions;

namespace StoCash.Domain.Tests;

public partial class CredentialTokenTests
{
	[Fact]
	public void Generate_ProducesAPrefixedTokenOfTheExpectedShape()
	{
		var apiKey = CredentialToken.Generate(CredentialToken.ApiKeyPrefix);
		var session = CredentialToken.Generate(CredentialToken.SessionPrefix);

		Assert.Matches(ApiKeyFormat(), apiKey);
		Assert.Matches(SessionFormat(), session);
	}

	/// <summary>
	/// The prefix is what lets the authentication path pick a store without
	/// querying both, so the two must never be confusable.
	/// </summary>
	[Fact]
	public void Generate_KeepsTheTwoCredentialKindsDistinguishable()
	{
		var apiKey = CredentialToken.Generate(CredentialToken.ApiKeyPrefix);

		Assert.StartsWith(CredentialToken.ApiKeyPrefix, apiKey, StringComparison.Ordinal);
		Assert.DoesNotContain(CredentialToken.SessionPrefix, apiKey, StringComparison.Ordinal);
	}

	[Fact]
	public void Generate_ProducesUniqueTokensAcrossManyCalls()
	{
		var tokens = Enumerable
			.Range(0, 2000)
			.Select(_ => CredentialToken.Generate(CredentialToken.ApiKeyPrefix))
			.ToHashSet();

		Assert.Equal(2000, tokens.Count);
	}

	[Fact]
	public void Hash_IsDeterministicAndDiffersPerToken()
	{
		var first = CredentialToken.Generate(CredentialToken.ApiKeyPrefix);
		var second = CredentialToken.Generate(CredentialToken.ApiKeyPrefix);

		Assert.Equal(CredentialToken.Hash(first), CredentialToken.Hash(first));
		Assert.NotEqual(CredentialToken.Hash(first), CredentialToken.Hash(second));
	}

	[Fact]
	public void Hash_DoesNotLeakTheTokenItself()
	{
		var token = CredentialToken.Generate(CredentialToken.ApiKeyPrefix);

		var hash = CredentialToken.Hash(token);

		Assert.DoesNotContain(token[3..], hash, StringComparison.OrdinalIgnoreCase);
		Assert.Equal(64, hash.Length);
	}

	/// <summary>
	/// An Authorization header is attacker-controlled, so an implausible value
	/// has to be rejected as a value, never by throwing and never by sizing a
	/// buffer from its length.
	/// </summary>
	[Theory]
	[InlineData("")]
	[InlineData("sk_")]
	public void TryHash_HandlesShortInput(string token)
	{
		var hashed = CredentialToken.TryHash(token, out var hash);

		Assert.Equal(token.Length > 0, hashed);
		Assert.Equal(token.Length > 0, hash is not null);
	}

	[Fact]
	public void TryHash_RejectsAnOverlongBearerValue()
	{
		var overlong = new string('A', 65);

		Assert.False(CredentialToken.TryHash(overlong, out var hash));
		Assert.Null(hash);
	}

	[Fact]
	public void Preview_KeepsOnlyAShortRecognizableHead()
	{
		var token = CredentialToken.Generate(CredentialToken.ApiKeyPrefix);

		var preview = CredentialToken.Preview(token);

		Assert.Equal(7, preview.Length);
		Assert.StartsWith(preview, token, StringComparison.Ordinal);
	}

	[GeneratedRegex("^sk_[0-9A-HJKMNPQRSTVWXYZ]{26}$")]
	private static partial Regex ApiKeyFormat();

	[GeneratedRegex("^st_[0-9A-HJKMNPQRSTVWXYZ]{26}$")]
	private static partial Regex SessionFormat();
}
