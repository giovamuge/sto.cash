using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace StoCash.Domain.Tests;

public partial class PkceTests
{
	/// <summary>
	/// RFC 7636 restricts the verifier to 43–128 unreserved characters. Ours
	/// must satisfy that without any escaping, since it goes into a form post.
	/// </summary>
	[Fact]
	public void Generate_ProducesAVerifierOfTheShapeTheSpecRequires()
	{
		var pair = Pkce.Generate();

		Assert.Equal(43, pair.Verifier.Length);
		Assert.Matches(UnreservedOnly(), pair.Verifier);
	}

	[Fact]
	public void Generate_ProducesAFreshVerifierEveryTime()
	{
		var verifiers = Enumerable.Range(0, 500).Select(_ => Pkce.Generate().Verifier).ToHashSet();

		Assert.Equal(500, verifiers.Count);
	}

	/// <summary>
	/// The challenge is what the provider stores and later compares against
	/// the verifier, so it has to be exactly BASE64URL(SHA256(verifier)) —
	/// recomputed here independently rather than trusting the implementation.
	/// </summary>
	[Fact]
	public void Challenge_IsTheUnpaddedBase64UrlSha256OfTheVerifier()
	{
		var pair = Pkce.Generate();

		var expected = Convert
			.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(pair.Verifier)))
			.Replace('+', '-')
			.Replace('/', '_')
			.TrimEnd('=');

		Assert.Equal(expected, pair.Challenge);
	}

	[Fact]
	public void Challenge_CarriesNoBase64Padding()
	{
		var pair = Pkce.Generate();

		Assert.DoesNotContain('=', pair.Challenge);
		Assert.DoesNotContain('+', pair.Challenge);
		Assert.DoesNotContain('/', pair.Challenge);
	}

	[Fact]
	public void Challenge_IsDeterministicForAGivenVerifier()
	{
		var pair = Pkce.Generate();

		Assert.Equal(pair.Challenge, Pkce.Challenge(pair.Verifier));
	}

	[Fact]
	public void ChallengeMethod_IsTheHashingOneNotPlain()
	{
		Assert.Equal("S256", Pkce.ChallengeMethod);
	}

	[GeneratedRegex("^[A-Za-z0-9\\-._~]+$")]
	private static partial Regex UnreservedOnly();
}
